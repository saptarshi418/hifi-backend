namespace Core.IServices.IAuth
{
    public interface IEmailSenderService
    {
        Task SendAsync(string to, string subject, string body);  // actual email sender service 

    }
}
