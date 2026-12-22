using WillianSuporte.Exception.ResouceErrors.DomainErrorMessages;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace WillianSuporte.Communication.Requests.User
{
    public class RequestUpdateUser : IValidatableObject
    {
        [StringLength(70, MinimumLength = 10, ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "EMPTY_USERNAME")]
        public string? Name { get; set; }

        [StringLength(11, MinimumLength = 11, ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "INVALID_PHONE_NUMBER")]
        public string? PhoneNumber { get; set; }
        public bool ClearPhoneNumber { get; set; }

        [StringLength(14, MinimumLength = 11, ErrorMessageResourceType = typeof(UserErrorMessages), ErrorMessageResourceName = "INVALID_CPF")]
        public string? Cpf { get; set; }
        public bool ClearCpf { get; set; }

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
        public bool ClearAddress { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var hasAddressData = new[] { Logradouro, Numero, Bairro, Cidade, Estado, Cep }
                .Any(value => !string.IsNullOrWhiteSpace(value));
            if (ClearAddress && hasAddressData)
            {
                yield return new ValidationResult(
                    "Não envie dados de endereço junto com ClearAddress.",
                    new[] { nameof(ClearAddress) });
            }

            if (ClearPhoneNumber && !string.IsNullOrWhiteSpace(PhoneNumber))
            {
                yield return new ValidationResult(
                    "Não envie PhoneNumber junto com ClearPhoneNumber.",
                    new[] { nameof(ClearPhoneNumber), nameof(PhoneNumber) });
            }

            if (ClearCpf && !string.IsNullOrWhiteSpace(Cpf))
            {
                yield return new ValidationResult(
                    "Não envie Cpf junto com ClearCpf.",
                    new[] { nameof(ClearCpf), nameof(Cpf) });
            }
        }
    }
}
