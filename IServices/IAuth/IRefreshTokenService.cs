using Core.Entities;

namespace Core.IServices.IAuth
{
    public interface IRefreshTokenService
    {
        Task<string> CreateAsync(User user);

        Task<Guid?> VerifyAsync(string refreshtoken);



        Task<bool> RevokeAsync(string refreshToken);
    }
}
