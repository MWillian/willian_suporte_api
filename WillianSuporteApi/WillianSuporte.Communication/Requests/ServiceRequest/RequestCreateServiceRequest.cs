using WillianSuporte.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace WillianSuporte.Communication.Requests.ServiceRequest
{
    public class RequestCreateServiceRequest
    {
        [Required(ErrorMessage = "Tipo do equipamento está vazio.")]
        public EquipmentType EquipmentType { get; set; }
        [Required(ErrorMessage = "A marca/modelo do dispositivo está vazio.")]
        [StringLength(100, ErrorMessage = "Marca/Modelo deve ter no máximo 100 caracteres.")]
        public string BrandModel { get; set; } = string.Empty;
        [Required(ErrorMessage = "A descrição inicial do problema do dispositivo está vazia.")]
        public string ReportedProblem { get; set; } = string.Empty;
    }
}
