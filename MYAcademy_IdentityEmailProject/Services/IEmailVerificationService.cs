using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Enums;

namespace MYAcademy_IdentityEmailProject.Services
{
    public interface IEmailVerificationService
    {
        string GenerateCode();

        Task<bool> SaveVerificationCodeAsync(
            AppUser user,
            string code);

        Task<EmailVerificationResult> VerifyCodeAsync(
            AppUser user,
            string code);

        bool CanResendCode(AppUser user);

        int GetRemainingResendSeconds(AppUser user);
    }
}