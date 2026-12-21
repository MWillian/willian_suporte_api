using WillianSuporte.Domain.Entities;

namespace WillianSuporte.Domain.Security.Tokens
{
    public interface ITokenGenerator
    {
        string GenerateToken(User user);
        string GenerateRefreshToken();
    }
}
