using MYAcademy_IdentityEmailProject.Settings;

namespace MYAcademy_IdentityEmailProject.Services;

// Dedicated directories only. Never use a shared parent as a cleanup/static-file root.
public sealed class StoragePaths
{
    public string AttachmentsPath { get; }
    public string ProfileImagesPath { get; }
    public string? DataProtectionKeysPath { get; }

    public StoragePaths(StorageSettings settings, IWebHostEnvironment environment)
    {
        try
        {
            var development = environment.IsDevelopment();
            var content = Path.GetFullPath(environment.ContentRootPath);
            var web = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(content, "wwwroot"));
            string Resolve(string? value, string? fallback)
            {
                if (string.IsNullOrWhiteSpace(value))
                    value = development ? fallback : null;
                if (string.IsNullOrWhiteSpace(value) || !Path.IsPathFullyQualified(value))
                    throw new InvalidOperationException();
                var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
                if (path == Path.GetPathRoot(path)) throw new InvalidOperationException();
                RejectLinks(path);
                if (!development && Overlap(path, content)) throw new InvalidOperationException();
                return path;
            }

            AttachmentsPath = Resolve(settings.AttachmentsPath, Path.Combine(content, "App_Data", "attachments"));
            ProfileImagesPath = Resolve(settings.ProfileImagesPath, Path.Combine(web, "uploads", "profiles"));
            DataProtectionKeysPath = development && string.IsNullOrWhiteSpace(settings.DataProtectionKeysPath)
                ? null : Resolve(settings.DataProtectionKeysPath, null);

            if (Overlap(AttachmentsPath, web) ||
                (DataProtectionKeysPath != null && Overlap(DataProtectionKeysPath, web)))
                throw new InvalidOperationException();
            // Even in development, the public mapping must be a dedicated subdirectory.
            if (Overlap(ProfileImagesPath, web) &&
                !ProfileImagesPath.StartsWith(Path.TrimEndingDirectorySeparator(web) + Path.DirectorySeparatorChar,
                    OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                throw new InvalidOperationException();
            var paths = new[] { AttachmentsPath, ProfileImagesPath, DataProtectionKeysPath }
                .OfType<string>().ToArray();
            for (var i = 0; i < paths.Length; i++)
                for (var j = i + 1; j < paths.Length; j++)
                    if (Overlap(paths[i], paths[j])) throw new InvalidOperationException();
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
        {
            throw new InvalidOperationException("StorageSettings geçersiz. Ayrı, mutlak ve güvenli depolama dizinleri yapılandırılmalıdır; production dizinleri uygulama paketinin dışında olmalıdır.");
        }
    }

    public void EnsureDirectories()
    {
        try
        {
            foreach (var path in new[] { AttachmentsPath, ProfileImagesPath, DataProtectionKeysPath }.OfType<string>())
            {
                RejectLinks(path);
                Directory.CreateDirectory(path);
                // Startup-only probe: never touch existing user files or key material.
                using var probe = new FileStream(Path.Combine(path, ".mailora-probe-" + Guid.NewGuid().ToString("N")),
                    FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException("Depolama dizinleri hazırlanamadı. Yapılandırmayı ve uygulamanın dosya erişim izinlerini kontrol edin.");
        }
    }

    private static bool Overlap(string left, string right)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        left = Path.TrimEndingDirectorySeparator(left);
        right = Path.TrimEndingDirectorySeparator(right);
        return left.Equals(right, comparison) ||
            left.StartsWith(right + Path.DirectorySeparatorChar, comparison) ||
            right.StartsWith(left + Path.DirectorySeparatorChar, comparison);
    }

    private static void RejectLinks(string path)
    {
        for (var directory = new DirectoryInfo(path); directory != null; directory = directory.Parent)
            if (directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException();
    }
}
