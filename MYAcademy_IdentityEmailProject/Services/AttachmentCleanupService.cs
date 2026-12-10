using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
namespace MYAcademy_IdentityEmailProject.Services;

// Recovery for interrupted uploads or failed physical deletion. Only old, unreferenced GUID files are removed.
public class AttachmentCleanupService(IServiceScopeFactory scopes, StoragePaths paths,
    ILogger<AttachmentCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(6));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var root = paths.AttachmentsPath;
                if (!Directory.Exists(root)) continue;
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<EmailContext>();
                foreach (var file in Directory.EnumerateFiles(root))
                {
                    var name = Path.GetFileName(file);
                    if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0 || !Guid.TryParseExact(name, "N", out _) || File.GetLastWriteTimeUtc(file) > DateTime.UtcNow.AddDays(-1)) continue;
                    if (!await db.MessageAttachments.AsNoTracking().AnyAsync(a => a.StorageName == name, stoppingToken))
                        File.Delete(file);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning("Sahipsiz ek dosyası temizliği ertelendi."); }
        }
    }
}
