using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.Repositories.Filters;

namespace WillianSuporte.Domain.Repositories
{
    public interface IUserRepository
    {
        Task Add(User user);
        Task<User?> GetByEmail(string email);
        Task<User?> GetById(Guid id);
        Task<PagedResult<User>> GetAll(UserFilters filters);
        Task Update(User user);
        Task<bool> ExistUserWithEmail(string email, Guid? currentUserId = null);
        Task<bool> ExistUserWithPhoneNumber(string phoneNumber, Guid? currentUserId = null);
        Task<bool> ExistUserByCpf(string cpf, Guid? currentUserId = null);
        Task<bool> IsActive(Guid id);
        Task<User?> GetByTokenAsync(string token);
        Task InvalidateTokensAsync(Guid userId, UserTokenPurpose purpose);
    }
}
