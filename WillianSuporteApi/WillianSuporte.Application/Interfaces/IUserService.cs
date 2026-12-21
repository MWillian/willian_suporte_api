using WillianSuporte.Communication.Requests.User;
using WillianSuporte.Communication.Responses;
using WillianSuporte.Communication.Responses.User;

namespace WillianSuporte.Application.Interfaces
{
    public interface IUserService
    {
        Task<ResponseUpdateUser> UpdateUser(Guid id, RequestUpdateUser request);
        Task<ResponseRegisterUser> RegisterUser(RequestRegisterUser request);
        Task<PagedResult<ResponseGetUser>> GetUserList(UserFilters filters);
        Task DeactivateUser(Guid id);
        Task ActivateUser(Guid id);
        Task<ResponseGetUser> GetUserById(Guid id);
    }
}
