using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.ValueObjects;
using WillianSuporte.Exception.ExceptionBase;
using System.Diagnostics;
using System.Security.Cryptography;

namespace WillianSuporte.Domain.Entities
{
    public class ServiceRequest
    {
        public Guid Id { get; private set; }
        public List<ServiceRequestItem> Items { get; private set; } = [];
        public string Protocol { get; private set; } = string.Empty;
        public Guid UserId { get; private set; }
        public ServiceRequestStatus Status { get; private set; } = ServiceRequestStatus.Created;
        public DateTime CreatedAt { get; private set; }
        public EquipmentType EquipmentType { get; private set; }
        public string BrandModel { get; private set; } = string.Empty;
        public string ReportedProblem { get; private set; } = string.Empty;
        public bool RequiresPickup { get; private set; }
        public Address? PickupAddress { get; private set; }
        public string TechnicalDiagnosis { get; private set; } = string.Empty;
        public decimal? PartsCost { get; private set; }
        public bool? RequiresDownPayment { get; private set; }
        public Guid? TechnicianId { get; private set; }
        public User? Technician { get; private set; }
        public DateTime? AcceptedAt { get; set; }
        public string? AcceptedIpAddress { get; set; }
        public string? AcceptedUserAgent { get; set; }
        public PaymentMethod PaymentMethod { get; private set; }
        public DateTime? PaymentDate { get; private set; }
        public DateTime? PaymentStatusRecordedAt { get; private set; }
        public bool IsPaid { get; private set; }

        public User User { get; private set; } = null!;
        private readonly List<ServiceRequestHistory> _histories = [];
        public IReadOnlyCollection<ServiceRequestHistory> Histories => _histories.AsReadOnly();
        private ServiceRequest() { }

        public ServiceRequest(
            Guid userId,
            EquipmentType equipmentType,
            string brandModel,
            string reportedProblem,
            bool requiresPickup = false,
            Address? pickupAddress = null)
        {
            ValidateUserId(userId);
            ValidateEquipmentType(equipmentType);
            ValidateBrandModel(brandModel);
            ValidateReportedProblem(reportedProblem);
            ValidatePickupAddress(requiresPickup, pickupAddress);

            Id = Guid.NewGuid();
            Protocol = GenerateProtocol();
            UserId = userId;
            CreatedAt = DateTime.UtcNow;
            EquipmentType = equipmentType;
            BrandModel = brandModel;
            ReportedProblem = reportedProblem;
            RequiresPickup = requiresPickup;
            PickupAddress = pickupAddress;
            Status = ServiceRequestStatus.Created;
        }

        private static void ValidatePickupAddress(bool requiresPickup, Address? pickupAddress)
        {
            if (requiresPickup && pickupAddress is null)
                throw new DomainException("Informe o endereço completo para a coleta do equipamento.");

            if (!requiresPickup && pickupAddress is not null)
                throw new DomainException("O endereço de coleta só deve ser informado quando a coleta for solicitada.");
        }

        private static string GenerateProtocol()
        {
            var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
            var randomPart = RandomNumberGenerator.GetInt32(0, 1000).ToString("D3");
            return $"{datePart}{randomPart}";
        }

        private void ValidateUserId(Guid userId)
        {
            if (userId == Guid.Empty)
                throw new DomainException("O usuário da solicitação é obrigatório.");
        }

        private void ValidateEquipmentType(EquipmentType equipmentType)
        {
            if (!Enum.IsDefined(typeof(EquipmentType), equipmentType))
                throw new DomainException("Tipo de equipamento inválido.");
        }

        private void ValidateBrandModel(string brandModel)
        {
            if (string.IsNullOrWhiteSpace(brandModel))
                throw new DomainException("Marca/Modelo é obrigatório.");

            if (brandModel.Length > 100)
                throw new DomainException("Marca/Modelo deve ter no máximo 100 caracteres.");
        }

        private void ValidateReportedProblem(string reportedProblem)
        {
            if (string.IsNullOrWhiteSpace(reportedProblem))
                throw new DomainException("Problema relatado é obrigatório.");
        }

        private void ValidateNonNegativeValue(decimal? value, string fieldName)
        {
            if (value.HasValue && value.Value < 0)
                throw new DomainException($"{fieldName} não pode ser negativo.");
        }
        public void AssignTechnician(Guid technicianId)
        {
            if (technicianId == Guid.Empty)
                throw new DomainException("O técnico da solicitação é obrigatório.");

            if (Status != ServiceRequestStatus.Created || TechnicianId.HasValue)
                throw new DomainException("Somente solicitações criadas e sem técnico podem ser aceitas.");

            TechnicianId = technicianId;
            Status = ServiceRequestStatus.Accepted;
            _histories.Add(new ServiceRequestHistory(
                this.Id,
                ServiceRequestHistoryStatus.Accepted,
                "Técnico aceitou a solicitação de serviço."));
        }
        public void ApproveBudget(string ipAddress, string userAgent)
        {
            if (Status != ServiceRequestStatus.Accepted)
            {
                throw new DomainException("O orçamento só pode ser aprovado após a aceitação do técnico.");
            }

            if (AcceptedAt != null)
            {
                throw new DomainException("Este orçamento já foi aprovado eletronicamente.");
            }

            AcceptedAt = DateTime.UtcNow;
            AcceptedIpAddress = ipAddress;
            AcceptedUserAgent = userAgent;

            StartProgress();
            _histories.Add(new ServiceRequestHistory(this.Id, ServiceRequestHistoryStatus.InProgress, "Cliente aprovou o orçamento eletronicamente."));
        }
        public void StartProgress()
        {
            if (Status != ServiceRequestStatus.Accepted)
            {
                throw new DomainException("A solicitação deve ser aceita pelo técnico antes de iniciar o serviço.");
            }
            Status = ServiceRequestStatus.InProgress;
        }

        public void Finish()
        {
            if (Status != ServiceRequestStatus.InProgress)
            {
                throw new DomainException("A solicitação de serviço deve estar no status Em Progresso para ser finalizada.");
            }
            if (!AcceptedAt.HasValue)
            {
                throw new DomainException("O orçamento precisa ser aprovado pelo cliente antes de finalizar o serviço.");
            }
            Status = ServiceRequestStatus.Finished;
            _histories.Add(new ServiceRequestHistory(this.Id, ServiceRequestHistoryStatus.Finished, "Serviço finalizado com sucesso."));
        }

        public void CancelByCustomer()
        {
            if (Status != ServiceRequestStatus.Created && Status != ServiceRequestStatus.Accepted)
            {
                throw new DomainException("O cliente só pode cancelar solicitações criadas ou aceitas, antes do início do serviço.");
            }
            Status = ServiceRequestStatus.Canceled;
            _histories.Add(new ServiceRequestHistory(this.Id, ServiceRequestHistoryStatus.Canceled, "Cliente cancelou a solicitação de serviço."));
        }

        public void CancelByTechnician()
        {
            if (Status != ServiceRequestStatus.InProgress || !TechnicianId.HasValue)
            {
                throw new DomainException("O técnico só pode cancelar uma solicitação em andamento que esteja atribuída a ele.");
            }

            Status = ServiceRequestStatus.Canceled;
            _histories.Add(new ServiceRequestHistory(this.Id, ServiceRequestHistoryStatus.Canceled, "Técnico cancelou a solicitação em andamento."));
        }

        public void Reject(Guid technicianId)
        {
            if (technicianId == Guid.Empty)
                throw new DomainException("O técnico responsável pela rejeição é obrigatório.");

            if (Status != ServiceRequestStatus.Created || TechnicianId.HasValue)
            {
                throw new DomainException("Somente solicitações criadas e sem técnico podem ser rejeitadas.");
            }

            TechnicianId = technicianId;
            Status = ServiceRequestStatus.Rejected;
            _histories.Add(new ServiceRequestHistory(this.Id, ServiceRequestHistoryStatus.Rejected, "Técnico rejeitou a solicitação de serviço."));
        }
        public void RegisterPaymentStatus(bool isPaid, PaymentMethod? paymentMethod)
        {
            if (Status != ServiceRequestStatus.Finished)
            {
                throw new DomainException("O pagamento só pode ser informado para solicitações finalizadas.");
            }

            if (!isPaid)
            {
                if (IsPaid)
                {
                    throw new DomainException("Não é possível alterar para não pago uma solicitação já paga.");
                }

                if (paymentMethod.HasValue)
                {
                    throw new DomainException("A forma de pagamento só deve ser informada quando a solicitação estiver paga.");
                }

                PaymentStatusRecordedAt = DateTime.UtcNow;
                return;
            }

            if (IsPaid)
            {
                throw new DomainException("O pagamento já foi processado para esta solicitação de serviço.");
            }

            if (!paymentMethod.HasValue || !Enum.IsDefined(typeof(PaymentMethod), paymentMethod.Value))
            {
                throw new DomainException("Informe uma forma de pagamento válida.");
            }

            PaymentMethod = paymentMethod.Value;
            PaymentDate = DateTime.UtcNow;
            PaymentStatusRecordedAt = PaymentDate;
            IsPaid = true;
        }

        public void SetTechnicalData(string technicalDiagnosis, decimal? partsCost)
        {
            if (Status == ServiceRequestStatus.Finished || IsPaid)
            {
                throw new DomainException("Os dados técnicos não podem ser alterados após a finalização ou o pagamento.");
            }

            if (Status != ServiceRequestStatus.Accepted && Status != ServiceRequestStatus.InProgress)
            {
                throw new DomainException("Os dados técnicos só podem ser alterados em solicitações aceitas ou em andamento.");
            }

            ValidateNonNegativeValue(partsCost, "Valor de peças");

            TechnicalDiagnosis = technicalDiagnosis;
            PartsCost = partsCost;
        }
        public void AddItems(List<ServiceRequestItem> incomingItems)
        {
            if (Status != ServiceRequestStatus.Created
                && Status != ServiceRequestStatus.Accepted
                && Status != ServiceRequestStatus.InProgress)
            {
                throw new DomainException("Os serviços só podem ser alterados durante a criação ou análise técnica.");
            }

            if (AcceptedAt.HasValue)
                throw new DomainException("Os serviços não podem ser alterados após a aprovação do orçamento.");

            foreach (var item in incomingItems)
            {
                if (!Items.Any(existing => existing.MaintenanceServiceId == item.MaintenanceServiceId))
                {
                    Items.Add(item);
                }
            }
        }

        public void UpdateItems(List<ServiceRequestItem> incomingItems)
        {
            if (Status != ServiceRequestStatus.Created
                && Status != ServiceRequestStatus.Accepted
                && Status != ServiceRequestStatus.InProgress)
            {
                throw new DomainException("Os serviços só podem ser alterados durante a criação ou análise técnica.");
            }

            if (AcceptedAt.HasValue)
                throw new DomainException("Os serviços não podem ser alterados após a aprovação do orçamento.");

            if (incomingItems == null || incomingItems.Count == 0)
            {
                throw new DomainException("Para gerar o orçamento, insira ao menos um serviço.");
            }

            Items ??= new List<ServiceRequestItem>();

            var itemsToRemove = Items
                .Where(existing => !incomingItems.Any(incoming => incoming.MaintenanceServiceId == existing.MaintenanceServiceId))
                .ToList();

            var itemsToAdd = incomingItems
                .Where(incoming => !Items.Any(existing => existing.MaintenanceServiceId == incoming.MaintenanceServiceId))
                .ToList();

            foreach (var item in itemsToRemove)
            {
                Items.Remove(item);
            }

            foreach (var item in itemsToAdd)
            {
                Items.Add(item);
            }
        }
    }
}
