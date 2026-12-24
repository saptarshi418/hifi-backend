namespace Core.Settings
{
    public class SmtpSettings
    {
        public string Host { get; set; } = "";
        public int Port { get; set; } = 1025;
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string FromName { get; set; } = "MyApp";
        public string FromAddress { get; set; } = "";

    }
}
