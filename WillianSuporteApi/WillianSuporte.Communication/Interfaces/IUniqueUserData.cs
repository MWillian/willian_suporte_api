namespace WillianSuporte.Communication.Interfaces
{
    public interface IUniqueUserData
    {
        string Email { get; }
        string? PhoneNumber { get; }
        string? Cpf { get; }
    }
}
