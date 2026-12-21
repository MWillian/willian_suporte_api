using System.ComponentModel.DataAnnotations;

namespace WillianSuporte.Communication.Requests.Auth
{
    public class RequestResendEmailConfirmation
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
