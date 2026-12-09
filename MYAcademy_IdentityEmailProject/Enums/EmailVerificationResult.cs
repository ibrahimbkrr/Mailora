namespace MYAcademy_IdentityEmailProject.Enums
{
    public enum EmailVerificationResult
    {
        Success = 0,
        InvalidCode = 1,
        ExpiredCode = 2,
        MaxAttemptsExceeded = 3,
        AlreadyConfirmed = 4,
        CodeNotFound = 5,
        UpdateFailed = 6
    }
}