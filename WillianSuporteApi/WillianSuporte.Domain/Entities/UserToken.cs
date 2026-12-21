using System.Security.Cryptography;
using WillianSuporte.Domain.Enums;

namespace WillianSuporte.Domain.Entities
{
    public class UserToken
    {
        public Guid Id { get; private set; }
        public string Token { get; private set; } = string.Empty;
        public DateTime ExpiresAt { get; private set; }
        public DateTime? UsedAt { get; private set; }
        public UserTokenPurpose Purpose { get; private set; }
        public string? PendingEmail { get; private set; }
        public string? PendingPasswordHash { get; private set; }

        public Guid UserId { get; private set; }
        public User User { get; private set; } = null!;
        private UserToken() { }
        public UserToken(Guid userId, UserTokenPurpose purpose, int expirationMinutes, string? pendingEmail = null, string? pendingPasswordHash = null)
        {
            Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            ExpiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes);
            UserId = userId;
            Purpose = purpose;
            PendingEmail = pendingEmail;
            PendingPasswordHash = pendingPasswordHash;
        }
        public void MarkAsUsed()
        {
            UsedAt = DateTime.UtcNow;
        }

        public bool IsValid() => UsedAt == null && DateTime.UtcNow <= ExpiresAt;
    }
}
