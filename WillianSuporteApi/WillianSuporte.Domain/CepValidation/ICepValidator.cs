namespace WillianSuporte.Domain.CepValidation
{
    public interface ICepValidator
    {
        Task<bool> IsValidCepAsync(string cep);
    }
}
