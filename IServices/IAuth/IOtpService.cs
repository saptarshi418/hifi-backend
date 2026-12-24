namespace Core.IServices.IAuth
{
    public interface IOtpService
    {
        Task<bool> SendOtpAsync(String purpose, string email); // create otp send to user and store to redis as well 

        Task<bool> VerifyOtpAsync(String purpose, String email, String otp); // returns true when successfully verified
                                                                             
    }
}
