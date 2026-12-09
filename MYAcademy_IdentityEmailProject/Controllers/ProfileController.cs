using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;
using System.Globalization;

namespace MYAcademy_IdentityEmailProject.Controllers;

[Authorize]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ProfileController : Controller
{
    private readonly UserManager<AppUser> _users;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ProfileController> _logger;
    private const string Prefix = "/uploads/profiles/";
    private const long MaxBytes = 2 * 1024 * 1024;
    private string Folder => Path.Combine(_environment.WebRootPath, "uploads", "profiles");

    public ProfileController(UserManager<AppUser> users, IWebHostEnvironment environment, ILogger<ProfileController> logger)
    {
        _users = users;
        _environment = environment;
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
            catch (Exception ex) when (ex is InvalidDataException or UnknownImageFormatException or InvalidImageContentException or NotSupportedException or ArgumentException)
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
        await file.CopyToAsync(input);
        if (input.Length > MaxBytes) throw new InvalidDataException();
        input.Position = 0;
        var format = Image.DetectFormat(input);
        if (format.Name.ToUpperInvariant() is not ("JPEG" or "PNG" or "WEBP")) throw new InvalidDataException();
        input.Position = 0;
        var options = new DecoderOptions { MaxFrames = 1, SkipMetadata = true };
        var info = Image.Identify(options, input);
        if (info.Width <= 0 || info.Height <= 0 || info.Width > 4096 || info.Height > 4096) throw new InvalidDataException();
        input.Position = 0;
        using var image = Image.Load(options, input);
        image.Mutate(x => x.Resize(new ResizeOptions { Size = new Size(512, 512), Mode = ResizeMode.Max }));
        using var output = new MemoryStream();
        await image.SaveAsync(output, new JpegEncoder { Quality = 85, SkipMetadata = true });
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
