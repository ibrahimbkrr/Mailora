using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;
using MYAcademy_IdentityEmailProject.Services;
using SkiaSharp;
using System.Globalization;

namespace MYAcademy_IdentityEmailProject.Controllers;

[Authorize]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ProfileController : Controller
{
    private readonly UserManager<AppUser> _users;
    private readonly StoragePaths _paths;
    private readonly ILogger<ProfileController> _logger;
    private const string Prefix = "/uploads/profiles/";
    private const long MaxBytes = 2 * 1024 * 1024;
    private string Folder => _paths.ProfileImagesPath;

    public ProfileController(UserManager<AppUser> users, StoragePaths paths, ILogger<ProfileController> logger)
    {
        _users = users;
        _paths = paths;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        return View(Build(user));
    }

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        return View(Build(user));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(3 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 2 * 1024 * 1024)]
    public async Task<IActionResult> Index([Bind("Name,Surname,Description,ProfileImage")] ProfileViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        model.Name = model.Name?.Trim() ?? "";
        model.Surname = model.Surname?.Trim() ?? "";
        model.Description = model.Description?.Trim();
        if (model.Name.Length < 2 || model.Name.Any(char.IsControl))
            ModelState.AddModelError(nameof(model.Name), "Geçerli bir ad giriniz.");
        if (model.Surname.Length < 2 || model.Surname.Any(char.IsControl))
            ModelState.AddModelError(nameof(model.Surname), "Geçerli bir soyad giriniz.");
        // Display-only properties are filled from Identity, never trusted from POST.
        FillDisplay(model, user);
        if (!ModelState.IsValid) return View(model);

        string? newUrl = null;
        if (model.ProfileImage != null)
        {
            try { newUrl = await StoreImageAsync(model.ProfileImage); }
            catch (Exception ex) when (ex is InvalidDataException or NotSupportedException or ArgumentException)
            {
                ModelState.AddModelError(nameof(model.ProfileImage), "Geçerli bir JPG, PNG veya WEBP seçin (en fazla 2 MB, 4096×4096 piksel).");
                return View(model);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning("Profil fotoğrafı kaydedilemedi.");
                ModelState.AddModelError(nameof(model.ProfileImage), "Fotoğraf kaydedilemedi. Tekrar deneyiniz.");
                return View(model);
            }
        }

        var oldUrl = user.ImageUrl;
        user.Name = model.Name;
        user.Surname = model.Surname;
        user.Description = model.Description;
        if (newUrl != null) user.ImageUrl = newUrl;
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            TryDelete(newUrl);
            ModelState.AddModelError("", "Profil güncellenemedi. Sayfayı yenileyip tekrar deneyiniz.");
            return View(model);
        }
        if (newUrl != null) TryDelete(oldUrl);
        TempData["ProfileSuccess"] = "Profiliniz başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePhoto()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        var oldUrl = user.ImageUrl;
        user.ImageUrl = null;
        var result = await _users.UpdateAsync(user);
        if (result.Succeeded)
        {
            TryDelete(oldUrl);
            TempData["ProfileSuccess"] = "Profil fotoğrafınız kaldırıldı.";
        }
        else TempData["ProfileError"] = "Fotoğraf kaldırılamadı. Tekrar deneyiniz.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> StoreImageAsync(IFormFile file)
    {
        if (file.Length <= 0 || file.Length > MaxBytes) throw new InvalidDataException();
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp")) throw new InvalidDataException();
        using var input = new MemoryStream();
        await using (var upload = file.OpenReadStream())
        {
            var block = new byte[81920];
            int count;
            while ((count = await upload.ReadAsync(block)) > 0)
            {
                if (input.Length + count > MaxBytes) throw new InvalidDataException();
                await input.WriteAsync(block.AsMemory(0, count));
            }
        }
        if (input.Length != file.Length) throw new InvalidDataException();
        using var decoded = ImageDecoder.DecodeFirstFrame(input.ToArray(), 4096, 4096L * 4096,
            SKEncodedImageFormat.Jpeg, SKEncodedImageFormat.Png, SKEncodedImageFormat.Webp);
        // The old pipeline did not auto-orient EXIF; preserve its pixel orientation.
        var scale = 512.0 / Math.Max(decoded.Width, decoded.Height);
        var width = Math.Clamp((int)Math.Round(decoded.Width * scale), 1, 512);
        var height = Math.Clamp((int)Math.Round(decoded.Height * scale), 1, 512);
        using var resized = decoded.Resize(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None))
            ?? throw new InvalidDataException();
        // Encode a fresh raster image: source EXIF/XMP/GPS metadata is not copied.
        using var image = SKImage.FromBitmap(resized) ?? throw new InvalidDataException();
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 85) ?? throw new InvalidDataException();
        using var output = new MemoryStream(encoded.ToArray(), writable: false);
        Directory.CreateDirectory(Folder);
        var name = Guid.NewGuid().ToString("N") + ".jpg";
        var path = Path.Combine(Folder, name);
        try
        {
            await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            output.Position = 0;
            await output.CopyToAsync(stream);
        }
        catch { TryDelete(Prefix + name); throw; }
        return Prefix + name;
    }

    private void TryDelete(string? url)
    {
        if (url == null || !url.StartsWith(Prefix, StringComparison.Ordinal)) return;
        var name = url[Prefix.Length..];
        if (!name.EndsWith(".jpg", StringComparison.Ordinal) || !Guid.TryParseExact(name[..^4], "N", out _)) return;
        try { System.IO.File.Delete(Path.Combine(Folder, name)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { _logger.LogWarning("Eski profil fotoğrafı kaldırılamadı."); }
    }

    private static ProfileViewModel Build(AppUser user)
    {
        var model = new ProfileViewModel { Name = user.Name ?? "", Surname = user.Surname ?? "", Description = user.Description };
        FillDisplay(model, user);
        return model;
    }

    private static void FillDisplay(ProfileViewModel model, AppUser user)
    {
        model.Username = user.UserName ?? "";
        model.Email = user.Email ?? "";
        model.EmailConfirmed = user.EmailConfirmed;
        model.ImageUrl = user.ImageUrl;
        var initials = string.Concat(new[] { user.Name, user.Surname }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()[0]));
        model.Initials = (initials.Length == 0 ? "K" : initials).ToUpper(CultureInfo.GetCultureInfo("tr-TR"));
    }
}
