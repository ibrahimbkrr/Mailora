namespace MYAcademy_IdentityEmailProject.Settings
{
    public class EmailVerificationSettings
    {
        public string SecretKey { get; set; } = string.Empty;

        public int CodeExpirationMinutes { get; set; } = 10;

        public int MaxFailedAttempts { get; set; } = 5;

        public int ResendCooldownSeconds { get; set; } = 60;
    }
}