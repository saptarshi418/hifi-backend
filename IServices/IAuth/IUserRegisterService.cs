using Core.Dto.User;
using Core.Result;

namespace Core.IServices.IAuth
{
    public interface IUserRegisterService
    {
        Task<ServiceResult> StartRegistrationAsync(CreateUserDto dto);  // check hash pass and store in redis 

        Task<ServiceResult> CompleteUserRegistrationAsync(String email, string otp);   // otp verify and store into db remove from redis 
    }
}
