using WillianSuporte.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace WillianSuporte.Communication.Requests.Payment
{
    public class RequestProcessPayment
    {
        [Required(ErrorMessage = "O método de pagamento é obrigatório.")]
        public PaymentMethod PaymentMethod { get; set; }
    }
}
