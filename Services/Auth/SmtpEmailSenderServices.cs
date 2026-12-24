using Core.IServices.IAuth;
using Core.Settings;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;


namespace Core.Services.Auth
{
    public class SmtpEmailSenderServices : IEmailSenderService
    {
        private readonly SmtpSettings _Settings;

        public SmtpEmailSenderServices(IOptions<SmtpSettings> options)
        {
            _Settings = options.Value;
        }
        public async Task SendAsync(string to, string subject, string body)
        {
            // build email
            var message = new MimeMessage();  // create a message instance 
            message.From.Add(new MailboxAddress(_Settings.FromName , _Settings.FromAddress)); 
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };

            // connect the smtp and send 
            using var client = new SmtpClient();
            await client.ConnectAsync(_Settings.Host, _Settings.Port, SecureSocketOptions.Auto);

            if (!string.IsNullOrEmpty(_Settings.Username))
            
                await client.AuthenticateAsync(_Settings.Username, _Settings.Password);

            await client.SendAsync(message);
            await client.DisconnectAsync(true);



        }
    }
}
