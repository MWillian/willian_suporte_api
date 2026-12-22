using System.ComponentModel.DataAnnotations;
using WillianSuporte.Domain.Enums;

namespace WillianSuporte.Communication.Requests.Payment
{
    public class RequestUpdatePaymentStatus
    {
        [Required(ErrorMessage = "Informe se a solicitação foi paga.")]
        public bool? IsPaid { get; set; }

        public PaymentMethod? PaymentMethod { get; set; }
    }
}
