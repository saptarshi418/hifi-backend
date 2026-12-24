namespace Core.Settings;

public class RefreshTokenSettings
{
    public int ExpiryDays { get; set; } = 7;
    public string Pepper { get; set; } = "";
}