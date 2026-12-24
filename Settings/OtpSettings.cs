namespace Core.Settings
{
    public class OtpSettings
    {
        public string Secret { get; set; } = "";
        public int ExpiryMinutes { get; set; } = 5;
        public int MaxAttempts { get; set; } = 5;
        public int ResendCooldownSeconds { get; set; } = 30;

    }
}
