using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MYAcademy_IdentityEmailProject.Settings;
using MailKit;
namespace MYAcademy_IdentityEmailProject.Services
{
    public class EmailService : IEmailService
    {
        private readonly SmtpSettings _smtpSettings;

        public EmailService(IOptions<SmtpSettings> options)
        {
            _smtpSettings = options.Value;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string body,
            bool isHtml = false)
        {
            // 1. SMTP yapılandırmasını kontrol et
            if (string.IsNullOrWhiteSpace(_smtpSettings.Host) ||
                string.IsNullOrWhiteSpace(_smtpSettings.Email) ||
                string.IsNullOrWhiteSpace(_smtpSettings.Password) ||
                string.IsNullOrWhiteSpace(_smtpSettings.DisplayName) ||
                _smtpSettings.Port <= 0 ||
                _smtpSettings.Port > 65535)
            {
                throw new InvalidOperationException(
                    "SMTP yapılandırması eksik veya geçersiz.");
            }

            // 2. E-posta nesnesini oluştur
            using var mimeMessage = new MimeMessage();

            // 3. Göndericiyi belirle
            mimeMessage.From.Add(
                new MailboxAddress(
                    _smtpSettings.DisplayName,
                    _smtpSettings.Email));

            // 4. Alıcıyı belirle
            mimeMessage.To.Add(
                MailboxAddress.Parse(toEmail));

            // 5. E-posta konusunu belirle
            mimeMessage.Subject = subject;

            // 6. E-posta içeriğini hazırla
            var bodyBuilder = new BodyBuilder();

            if (isHtml)
            {
                bodyBuilder.HtmlBody = body;
            }
            else
            {
                bodyBuilder.TextBody = body;
            }

            mimeMessage.Body = bodyBuilder.ToMessageBody();

            // 7. SMTP istemcisini oluştur
            using var smtpClient = new SmtpClient();

            // 8. SMTP sunucusuna bağlan
            var socketOptions = _smtpSettings.Port switch
            {
                465 => SecureSocketOptions.SslOnConnect,

                587 => SecureSocketOptions.StartTls,

                _ => throw new InvalidOperationException(
                    "Desteklenmeyen SMTP portu.")
            };

            await smtpClient.ConnectAsync(
                _smtpSettings.Host,
                _smtpSettings.Port,
                socketOptions);

            // 9. Kimlik doğrulaması yap
            await smtpClient.AuthenticateAsync(
                _smtpSettings.Email,
                _smtpSettings.Password);

            // 10. E-postayı gönder
            await smtpClient.SendAsync(mimeMessage);

            // 11. SMTP bağlantısını kapat
            await smtpClient.DisconnectAsync(true);
        }
    }
}