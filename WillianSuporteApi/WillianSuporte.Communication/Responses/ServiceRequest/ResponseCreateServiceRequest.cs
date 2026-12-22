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
        public bool RequiresPickup { get; set; }
        public ResponsePickupAddress? PickupAddress { get; set; }
        public List<int> ServiceIds { get; set; } = [];
    }

    public class ResponsePickupAddress
    {
        public string Logradouro { get; set; } = string.Empty;
        public string Numero { get; set; } = string.Empty;
        public string Bairro { get; set; } = string.Empty;
        public string Cidade { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string Cep { get; set; } = string.Empty;
    }
}
