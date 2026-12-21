using WillianSuporte.Domain.Security.Cryptography;

namespace WillianSuporte.Infrastructure.Security.Cryptography
{
    public class Bcrypter : IPasswordEncrypter
    {
        public string Encrypt(string password)
        {
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
            return passwordHash;
        }

        public bool Verify(string password, string passwordHash) => BCrypt.Net.BCrypt.Verify(password, passwordHash);
    }
}
