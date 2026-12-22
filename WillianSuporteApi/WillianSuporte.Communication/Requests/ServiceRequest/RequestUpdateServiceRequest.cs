using System.ComponentModel.DataAnnotations;

namespace WillianSuporte.Communication.Requests.ServiceRequest
{
    public class RequestUpdateServiceRequest
    {
        public string? TechnicalDiagnosis { get; set; }
        [Range(0, double.MaxValue, ErrorMessage = "Valor de peças não pode ser negativo.")]
        public decimal? PartsCost { get; set; }

        public List<int> ServiceIds { get; set; } = [];
    }
}
