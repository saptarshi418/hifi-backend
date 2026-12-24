using Core.Entities;

namespace Core.IServices.IAuth
{
    public interface IRefreshTokenService
    {
        Task<string> CreateAsync(User user);

        Task<bool> VerifyAsync(Guid userId, string refreshtoken);

        //Task RevokeAsync(Guid useId, string refreshtoken);
    }
}
