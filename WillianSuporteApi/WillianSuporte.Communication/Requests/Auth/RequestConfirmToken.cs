using System.ComponentModel.DataAnnotations;

namespace WillianSuporte.Communication.Requests.Auth
{
    public class RequestConfirmToken
    {
        [Required]
        public string Token { get; set; } = string.Empty;
    }
}
