using WillianSuporte.Domain.Enums;

namespace WillianSuporte.Communication.Responses.ServiceRequest
{
    public class ResponseUpdateServiceRequest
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
        public string? TechnicalDiagnosis { get; set; }
        public decimal? PartsCost { get; set; }
        public bool? RequiresDownPayment { get; set; }
        public List<int> ServiceIds { get; set; } = [];
    }
}
