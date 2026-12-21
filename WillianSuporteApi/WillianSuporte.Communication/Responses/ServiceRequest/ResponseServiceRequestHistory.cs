using WillianSuporte.Domain.Enums;

namespace WillianSuporte.Communication.Responses.ServiceRequest
{
    public class ResponseServiceRequestHistory
    {
        public ServiceRequestHistoryStatus Status { get; set; }
        public string Description { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
