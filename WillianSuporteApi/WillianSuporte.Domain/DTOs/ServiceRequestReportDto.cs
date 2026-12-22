using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.ValueObjects;

namespace WillianSuporte.Domain.DTOs
{
    public record ServiceRequestReportDto
    {
        public string Protocol { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerCpf { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public EquipmentType Equipment { get; set; }
        public string BrandModel { get; set; } = string.Empty;
        public string ReportedProblem { get; set; } = string.Empty;
        public bool RequiresPickup { get; set; }
        public Address? PickupAddress { get; set; }
        public string? TechnicalDiagnosis { get; set; } = string.Empty;
        public decimal? PartsCost { get; set; }
        public ServiceRequestStatus Status { get; set; }
        public DateTime? AcceptedAt { get; set; }
        public List<MaintenanceServiceItemDto> Services { get; set; } = [];
    }
    public record MaintenanceServiceItemDto
    {
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; } = 1;
    }
    public record ReceiptReportDto
    {
        public string Protocol { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerCpf { get; set; } = string.Empty;
        public EquipmentType Equipment { get; set; }
        public string BrandModel { get; set; } = string.Empty;
        public decimal? PartsCost { get; set; }
        public List<MaintenanceServiceItemDto> Services { get; set; } = [];
        public decimal? TotalAmount { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
    }
}
