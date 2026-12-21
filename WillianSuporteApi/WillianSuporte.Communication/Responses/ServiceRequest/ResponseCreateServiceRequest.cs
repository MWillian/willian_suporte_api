namespace WillianSuporte.Communication.Responses.ServiceRequest
{
    public class ResponseCreateServiceRequest
    {
        public Guid Id { get; set; }
        public string Protocol { get; set; } = string.Empty;
        public Guid UserId { get; set; }
        public int Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public int EquipmentType { get; set; }
        public string BrandModel { get; set; } = string.Empty;
        public string ReportedProblem { get; set; } = string.Empty;
    }
}
