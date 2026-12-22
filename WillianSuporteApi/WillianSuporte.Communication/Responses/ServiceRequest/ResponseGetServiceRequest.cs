using WillianSuporte.Domain.Enums;

namespace WillianSuporte.Communication.Responses.ServiceRequest
{
    public class ResponseGetServiceRequest
    {
        public Guid Id { get; set; }
        public string Protocol { get; set; } = string.Empty;
        public Guid UserId { get; set; }
        public ServiceRequestStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public EquipmentType EquipmentType { get; set; }
        public string BrandModel { get; set; } = string.Empty;
        public string ReportedProblem { get; set; } = string.Empty;
        public bool RequiresPickup { get; set; }
        public ResponsePickupAddress? PickupAddress { get; set; }
        public string? TechnicalDiagnosis { get; set; } = string.Empty;
        public decimal? PartsCost { get; set; }
        public bool? RequiresDownPayment { get; set; }
        public DateTime? AcceptedAt { get; set; }
        public List<int> ServiceIds { get; set; } = [];
        public PaymentMethod? PaymentMethod { get; set; }
        public DateTime? PaymentDate { get; set; }
        public DateTime? PaymentStatusRecordedAt { get; set; }
        public bool IsPaid => PaymentDate.HasValue;
    }
}
