using WillianSuporte.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace WillianSuporte.Communication.Requests.ServiceRequest
{
    public class RequestCreateServiceRequest : IValidatableObject
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecione um serviço válido do catálogo.")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Tipo do equipamento está vazio.")]
        public EquipmentType EquipmentType { get; set; }
        [Required(ErrorMessage = "A marca/modelo do dispositivo está vazio.")]
        [StringLength(100, ErrorMessage = "Marca/Modelo deve ter no máximo 100 caracteres.")]
        public string BrandModel { get; set; } = string.Empty;
        [Required(ErrorMessage = "A descrição inicial do problema do dispositivo está vazia.")]
        public string ReportedProblem { get; set; } = string.Empty;

        public bool RequiresPickup { get; set; }
        [StringLength(120)]
        public string? PickupLogradouro { get; set; }
        [StringLength(20)]
        public string? PickupNumero { get; set; }
        [StringLength(80)]
        public string? PickupBairro { get; set; }
        [StringLength(80)]
        public string? PickupCidade { get; set; }
        [StringLength(2, MinimumLength = 2)]
        public string? PickupEstado { get; set; }
        [StringLength(9, MinimumLength = 8)]
        public string? PickupCep { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var address = new[]
            {
                PickupLogradouro,
                PickupNumero,
                PickupBairro,
                PickupCidade,
                PickupEstado,
                PickupCep
            };
            var hasAddressData = address.Any(value => !string.IsNullOrWhiteSpace(value));

            if (RequiresPickup && address.Any(string.IsNullOrWhiteSpace))
            {
                yield return new ValidationResult(
                    "Informe o endereço completo para a coleta do equipamento.",
                    new[]
                    {
                        nameof(PickupLogradouro),
                        nameof(PickupNumero),
                        nameof(PickupBairro),
                        nameof(PickupCidade),
                        nameof(PickupEstado),
                        nameof(PickupCep)
                    });
            }
            else if (!RequiresPickup && hasAddressData)
            {
                yield return new ValidationResult(
                    "Os dados de coleta só devem ser informados quando RequiresPickup estiver ativado.",
                    new[] { nameof(RequiresPickup) });
            }
        }
    }
}
