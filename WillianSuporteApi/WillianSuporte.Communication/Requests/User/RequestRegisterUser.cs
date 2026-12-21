using WillianSuporte.Exception.ResouceErrors;
using WillianSuporte.Exception.ResouceErrors.DomainErrorMessages;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using System.Linq;
using WillianSuporte.Communication.Interfaces;

namespace WillianSuporte.Communication.Requests.User
{
    public class RequestRegisterUser : IUniqueUserData, IValidatableObject
    {
        [Required(ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "EMPTY_USERNAME")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "EMPTY_EMAIL")]
        [EmailAddress(ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "INVALID_EMAIL")]
        [StringLength(40)]
        public string Email { get; set; } = string.Empty;

        [StringLength(11, MinimumLength = 11, ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "INVALID_PHONE_NUMBER")]
        public string? PhoneNumber { get; set; }

        [StringLength(14, MinimumLength = 11, ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "INVALID_CPF")]
        public string? Cpf { get; set; }

        [Required(ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "EMPTY_PASSWORD")]
        [StringLength(40, MinimumLength = 8, ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "INVALID_PASSWORD")]
        public string Password { get; set; } = string.Empty;

        [StringLength(2, MinimumLength = 2)]
        public string? Estado { get; set; }

        [StringLength(9, MinimumLength = 8)]
        public string? Cep { get; set; }

        [StringLength(120)]
        public string? Logradouro { get; set; }
        [StringLength(20)]
        public string? Numero { get; set; }
        [StringLength(80)]
        public string? Bairro { get; set; }
        [StringLength(80)]
        public string? Cidade { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var addressValues = new[] { Logradouro, Numero, Bairro, Cidade, Estado, Cep };
            var suppliedAddressValues = addressValues.Count(value => !string.IsNullOrWhiteSpace(value));
            if (suppliedAddressValues != 0 && suppliedAddressValues != addressValues.Length)
            {
                yield return new ValidationResult(
                    "Informe todos os campos do endereço ou deixe todos vazios.",
                    new[] { nameof(Logradouro), nameof(Numero), nameof(Bairro), nameof(Cidade), nameof(Estado), nameof(Cep) });
            }
        }
    }
}
