namespace WillianSuporte.Communication.Responses.User
{
    public class ResponseRegisterUser
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool EmailConfirmationRequired { get; set; } = true;
    }
}
