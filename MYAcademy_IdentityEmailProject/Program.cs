using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Services;
using MYAcademy_IdentityEmailProject.Settings;

var builder = WebApplication.CreateBuilder(args);

// Reject the hosting opt-in that can install unrestricted forwarding before this pipeline.
if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED"), "true", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Genel forwarded-header modu yerine platformun güvenilir proxy entegrasyonunu veya ReverseProxySettings:KnownProxies yapılandırmasını kullanın.");

// Optional explicit single-hop proxy trust. No trust-all forwarded-header mode.
var proxyAddresses = builder.Configuration.GetSection("ReverseProxySettings:KnownProxies").Get<string[]>() ?? [];
var trustedProxies = new List<IPAddress>();
foreach (var address in proxyAddresses)
{
    if (!IPAddress.TryParse(address, out var ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any))
        throw new InvalidOperationException("ReverseProxySettings:KnownProxies yalnızca açık güvenilir proxy IP adresleri içermelidir.");
    trustedProxies.Add(ip);
}
if (trustedProxies.Count > 0)
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        foreach (var ip in trustedProxies) options.KnownProxies.Add(ip);
    });

var storageSettings = builder.Configuration.GetSection("StorageSettings").Get<StorageSettings>() ?? new();
var storagePaths = new StoragePaths(storageSettings, builder.Environment);
builder.Services.AddSingleton(storagePaths);
if (storagePaths.DataProtectionKeysPath != null)
{
    // Custom persistence needs deployment-managed ACLs and encryption at rest.
    builder.Services.AddDataProtection().SetApplicationName("Mailora")
        .PersistKeysToFileSystem(new DirectoryInfo(storagePaths.DataProtectionKeysPath));
}
if (!builder.Environment.IsDevelopment())
{
    var resetUrl = builder.Configuration["PasswordResetSettings:BaseUrl"];
    if (!Uri.TryCreate(resetUrl, UriKind.Absolute, out var resetUri) ||
        resetUri.Scheme != Uri.UriSchemeHttps || resetUri.IsLoopback ||
        resetUri.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
        !string.IsNullOrEmpty(resetUri.UserInfo) || !string.IsNullOrEmpty(resetUri.Query) ||
        !string.IsNullOrEmpty(resetUri.Fragment))
        throw new InvalidOperationException("Production PasswordResetSettings:BaseUrl için geçerli, yerel olmayan bir HTTPS adresi gereklidir.");
}


// ==========================================
// VER�TABANI
// ==========================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Veritabanı bağlantı adresi bulunamadı.");

builder.Services.AddDbContext<EmailContext>(options =>
{
    options.UseSqlServer(connectionString);
});


// ==========================================
// IDENTITY
// ==========================================

builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredUniqueChars = 1;

    options.User.RequireUniqueEmail = true;

    options.SignIn.RequireConfirmedEmail = true;

    options.Lockout.DefaultLockoutTimeSpan =
        TimeSpan.FromMinutes(5);

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<EmailContext>()
.AddDefaultTokenProviders();


// ==========================================
// TOKEN GE�ERL�L�K S�RES�
// ==========================================

builder.Services.Configure<DataProtectionTokenProviderOptions>(
    options =>
    {
        options.TokenLifespan = TimeSpan.FromMinutes(30);
    });


// ==========================================
// MVC
// ==========================================

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddScoped<AttachmentService>();
builder.Services.AddScoped<RecipientService>();
builder.Services.AddScoped<MessageDeliveryService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddHostedService<AttachmentCleanupService>();


// ==========================================
// SMTP AYARLARI
// ==========================================

builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection("SmtpSettings"));


// ==========================================
// E-POSTA DO�RULAMA AYARLARI
// ==========================================

builder.Services.Configure<EmailVerificationSettings>(
    builder.Configuration.GetSection(
        "EmailVerificationSettings"));


// ==========================================
// ��FRE SIFIRLAMA AYARLARI
// ==========================================

builder.Services.Configure<PasswordResetSettings>(
    builder.Configuration.GetSection(
        "PasswordResetSettings"));


// ==========================================
// SERV�SLER
// ==========================================

builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddScoped<
    IEmailVerificationService,
    EmailVerificationService>();


// ==========================================
// COOKIE AYARLARI
// ==========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Login/SignIn";
    options.AccessDeniedPath = "/ErrorPages/Page403";

    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;

    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});


// ==========================================
// RATE LIMITING
// ==========================================

// These IP limits are per process/instance; the first deployment uses one instance.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;


    // Kullan�c� kay�t s�n�r�

    options.AddPolicy("RegisterPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));


    // Kullan�c� giri� s�n�r�

    options.AddPolicy("LoginPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));


    // E-posta do�rulama s�n�r�

    options.AddPolicy("VerifyEmailPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));


    // Yeniden kod g�nderme s�n�r�

    options.AddPolicy("ResendCodePolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));


    // �ifremi unuttum istek s�n�r�

    options.AddPolicy("ForgotPasswordPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));


    // �ifre s�f�rlama istek s�n�r�

    options.AddPolicy("ResetPasswordPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));


    // �ifre de�i�tirme istek s�n�r� (YEN�)

    options.AddPolicy("ChangePasswordPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Mesaj g�nderme istek s�n�r�

    options.AddPolicy("SendMessagePolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // �stek s�n�r� a��ld���nda

    options.OnRejected = async (context, cancellationToken) =>
    {
        var response = context.HttpContext.Response;

        response.StatusCode =
            StatusCodes.Status429TooManyRequests;

        response.ContentType = "text/plain; charset=utf-8";

        response.Headers["Cache-Control"] = "no-store";

        if (context.Lease.TryGetMetadata(
            MetadataName.RetryAfter,
            out var retryAfter))
        {
            response.Headers["Retry-After"] =
                Math.Ceiling(retryAfter.TotalSeconds)
                    .ToString(
                        System.Globalization.CultureInfo
                            .InvariantCulture);
        }

        await response.WriteAsync(
            "Çok fazla işlem gerçekleştirdiniz. " +
            "Lütfen bir süre sonra tekrar deneyiniz.",
            cancellationToken);
    };
});


// ==========================================
// APPLICATION
// ==========================================

var app = builder.Build();

if (trustedProxies.Count > 0) app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

storagePaths.EnsureDirectories();
var profileImagesPath = storagePaths.ProfileImagesPath;

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider =
        new Microsoft.Extensions.FileProviders
            .PhysicalFileProvider(profileImagesPath),

    RequestPath = "/uploads/profiles"
});

app.UseStatusCodePagesWithReExecute(
    "/ErrorPages/Page{0}");

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();
app.MapHub<MYAcademy_IdentityEmailProject.Hubs.NotificationHub>("/hubs/notifications").RequireAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
