using Core.Result;


namespace Core.IServices.IAuth
{
    public interface IUserAuthService
    {
        Task<ServiceResultData<AuthTokens>> LoginUserAsync(string email, string password);

        //Task<ServiceResult> ForgotPasswordUserAsync(string email , string purpose);

        //Task<ServiceResult> DeleteUserAsync(string email , string purpose);

        //Task<ServiceResult> ChangePasswordUserAsync(string email, string oldPassword, string newPassword , string purpose);


    }
}
