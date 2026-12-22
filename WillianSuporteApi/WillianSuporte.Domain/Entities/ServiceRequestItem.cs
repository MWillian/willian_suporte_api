using WillianSuporte.Domain.Enums;
using WillianSuporte.Exception.ExceptionBase;

namespace WillianSuporte.Domain.Entities
{
    public class ServiceRequestItem
    {
        public Guid ServiceRequestId { get; private set; }
        public int MaintenanceServiceId { get; private set; }
        public string ServiceName { get; private set; } = string.Empty;
        public MaintenanceServiceCategories ServiceCategory { get; private set; }
        public decimal UnitPrice { get; private set; }
        public int Quantity { get; private set; }

        public ServiceRequest ServiceRequest { get; private set; } = null!;
        public MaintenanceService MaintenanceService { get; private set; } = null!;

        private ServiceRequestItem() { }

        public ServiceRequestItem(
            int maintenanceServiceId,
            string serviceName,
            MaintenanceServiceCategories serviceCategory,
            decimal unitPrice,
            int quantity = 1)
        {
            ValidateMaintenanceServiceId(maintenanceServiceId);
            ValidateServiceName(serviceName);
            ValidateServiceCategory(serviceCategory);
            ValidateUnitPrice(unitPrice);
            ValidateQuantity(quantity);

            MaintenanceServiceId = maintenanceServiceId;
            ServiceName = serviceName.Trim();
            ServiceCategory = serviceCategory;
            UnitPrice = unitPrice;
            Quantity = quantity;
        }

        private void ValidateMaintenanceServiceId(int maintenanceServiceId)
        {
            if (maintenanceServiceId <= 0)
                throw new DomainException("O id do serviço de manutenção é inválido.");
        }

        private void ValidateUnitPrice(decimal unitPrice)
        {
            if (unitPrice < 0)
                throw new DomainException("O valor unitário do serviço não pode ser negativo.");
        }

        private void ValidateServiceName(string serviceName)
        {
            if (string.IsNullOrWhiteSpace(serviceName) || serviceName.Length > 50)
                throw new DomainException("O nome do serviço do catálogo é inválido.");
        }

        private void ValidateServiceCategory(MaintenanceServiceCategories serviceCategory)
        {
            if (!Enum.IsDefined(typeof(MaintenanceServiceCategories), serviceCategory))
                throw new DomainException("A categoria do serviço do catálogo é inválida.");
        }

        private void ValidateQuantity(int quantity)
        {
            if (quantity <= 0)
                throw new DomainException("A quantidade do serviço deve ser maior que zero.");
        }
    }
}
