using WillianSuporte.Domain.Enums;

namespace WillianSuporte.Communication.Responses.MaintenanceService
{
    public class ResponseUpdateMaintenanceService
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
        public MaintenanceServiceCategories Category { get; set; }
    }
}
