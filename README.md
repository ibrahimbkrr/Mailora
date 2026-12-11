# Mailora

### A Modern Email Management Application Built with ASP.NET Core MVC

Mailora is an educational and personal portfolio application for internal messaging, outbound SMTP delivery, message organization, and account management. Built with ASP.NET Core MVC, Identity, Entity Framework Core, SQL Server, MailKit, SignalR, and SkiaSharp, it offers a responsive mailbox interface. External mailbox retrieval through IMAP or POP3 is not supported.

![.NET 10 LTS](https://img.shields.io/badge/.NET-10_LTS-512BD4)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4)
![EF Core 10](https://img.shields.io/badge/EF_Core-10-512BD4)
![SQL Server](https://img.shields.io/badge/Database-SQL_Server-512BD4)
![Identity](https://img.shields.io/badge/Auth-ASP.NET_Core_Identity-512BD4)
![SignalR](https://img.shields.io/badge/Real--time-SignalR-512BD4)
![MailKit](https://img.shields.io/badge/SMTP-MailKit-512BD4)
![SkiaSharp](https://img.shields.io/badge/Images-SkiaSharp-512BD4)

![Mailora dashboard showing mailbox statistics in dark mode](docs/screenshots/dashboard-dark.png)

## Features

- **Accounts:** Registration, six-digit email verification, login/remember-me, POST logout, password change/reset, profile editing and image upload/removal, custom error pages.
- **Mailbox:** Inbox, sent, drafts, starred, archive and trash; read/unread, restore, search/filtering, pagination, optional categories and uncategorized filtering. Bulk actions support up to 100 selected messages with ownership checks.
- **Composition:** Validated internal/external recipients, To/CC/BCC (20 recipients total), replies, forwards, conversation threads, editable drafts, attachments and recipient-level delivery states. Unique submission identifiers reduce duplicate submissions.
- **Notifications:** Authenticated user-specific SignalR notifications, paginated history, unread counts, dynamic mailbox/category counters and reconnect handling.
- **Dashboard:** Inbox, sent, unread, starred, draft, archive and trash totals; seven-day activity (UTC), category distribution and five recent messages.
- **Interface:** Responsive Razor views, persistent light/dark/system themes, collapsible sidebar and consistent mailbox/account screens. The UI is primarily Turkish.

Delivery states are `Pending`, `Delivered`, `Failed` and `Unknown`. External SMTP acceptance is not confirmed inbox delivery; ambiguous outcomes remain unknown without automatic resend. Permanent removal affects the current user's mailbox visibility, not another participant's copy or guaranteed physical erasure.

## Screenshots

The dark dashboard preview appears above. Expand the groups below to explore the Turkish-language interface.

<details><summary>Dashboard and Themes — light mode (dark preview above)</summary>

![Mailora dashboard with mailbox totals and charts in light mode](docs/screenshots/dashboard-light.png)
</details>

### Mailbox Management

![Mailora inbox with message list and category badges in dark mode](docs/screenshots/inbox-dark.png)

<details><summary>Sent messages and archive</summary>

**Sent messages — light mode**

![Mailora sent messages with recipient delivery states in light mode](docs/screenshots/sendbox-light.png)

**Archive — dark mode**

![Mailora archive with search and message actions in dark mode](docs/screenshots/archive-dark.png)
</details>

### Message Composition

![Mailora compose form with To, CC, BCC and optional category fields](docs/screenshots/create-message-dark-top.png)

<details><summary>Compose — message body, attachments and draft actions</summary>

![Mailora message body and attachment upload area with send and save draft actions](docs/screenshots/create-message-dark-bottom.png)
</details>

<details><summary>Notifications — connection-unavailable state</summary>

![Mailora notification center displaying a real-time connection warning](docs/screenshots/notifications-dark.png)

This capture shows a connection warning, not a successful SignalR connection.
</details>

<details><summary>Account Management — profile and account settings</summary>

**Profile — dark mode**

![Mailora profile editing screen in dark mode](docs/screenshots/profile-dark.png)

**Account settings — dark mode**

![Mailora account settings with verification status and session actions](docs/screenshots/settings-dark.png)
</details>

<details><summary>Authentication — login, registration and email verification</summary>

**Login — dark mode**

![Mailora login screen in dark mode](docs/screenshots/login-dark.png)

<table>
<tr><th>Registration</th><th>Email verification</th></tr>
<tr>
<td width="60%" valign="top"><img src="docs/screenshots/register-dark.png" alt="Mailora registration form with password requirements and privacy acceptance" width="100%"></td>
<td width="40%" valign="top"><img src="docs/screenshots/verify-email-dark.png" alt="Mailora six-digit email verification form" width="100%"></td>
</tr>
</table>
</details>

## Technology Stack

| Area | Technologies and versions |
| --- | --- |
| Backend | .NET 10 LTS (`net10.0`), ASP.NET Core MVC, ASP.NET Core Identity |
| Persistence | SQL Server; EF Core, SQL Server provider, Design, and Tools **10.0.16** |
| Identity persistence | Microsoft.AspNetCore.Identity.EntityFrameworkCore **10.0.16** |
| Email | MailKit **5.0.0**, MimeKit through MailKit, SMTP |
| Real-time | ASP.NET Core SignalR; browser client **9.0.0** |
| Frontend | Razor, HTML, CSS, JavaScript; mailbox Bootstrap **5.3.3**, Bootstrap Icons **1.11.3**; jQuery validation assets |
| Images | SkiaSharp **4.159.0** and SkiaSharp.NativeAssets.Linux.NoDependencies **4.159.0** |

## Application Architecture

Mailora is a single ASP.NET Core MVC application. Razor views and view models present data; controllers enforce ownership and coordinate EF Core and services. Services handle verification, recipients, SMTP, storage and notifications. ViewComponents prepare reusable UI sections; Identity manages accounts.
```mermaid
flowchart LR
    UI[Browser / Razor UI] --> MVC[MVC Controllers]
    VC[ViewComponents] --> EF[EmailContext / EF Core]
    MVC --> EF
    MVC --> Services[Application Services]
    MVC --> Identity[ASP.NET Core Identity]
    Identity --> EF
    Services --> EF
    EF --> DB[(SQL Server)]
    Services --> SMTP[SMTP Provider]
    Services --> Storage[Configured File Storage]
    MVC --> Storage
    Services --> Hub[SignalR Notification Hub]
    Hub --> UI
```

## Project Structure

```text
Mailora/
├── MYAcademy_IdentityEmailProject.sln
├── MYAcademy_IdentityEmailProject/
│   ├── Context/          # EF Core context and relationship configuration
│   ├── Controllers/      # MVC endpoints and request/authorization handling
│   ├── Entities/         # Identity user and messaging persistence models
│   ├── Enums/            # Message and verification state definitions
│   ├── Hubs/             # Authenticated notification hub
│   ├── Migrations/       # SQL Server migration history and model snapshot
│   ├── Models/           # Form, display, and page view models
│   ├── Properties/       # Local launch profiles
│   ├── Services/         # Verification, recipients, SMTP, files, notifications
│   ├── Settings/         # SMTP, verification, reset URL, and storage settings
│   ├── ViewComponents/   # Reusable view preparation, including mailbox counters
│   ├── Views/            # Razor pages, layouts, and partial views
│   ├── wwwroot/          # Stylesheets, scripts, and static assets
│   ├── MYAcademy_IdentityEmailProject.csproj
│   ├── Program.cs
│   └── appsettings.json
├── docs/
│   └── screenshots/  # 13 supplied UI screenshots
├── .gitignore
└── README.md
```

## Database Models

| Model | Responsibility |
| --- | --- |
| `AppUser` | Identity account, profile fields, and protected verification-code state |
| `Message` | Content, sender, draft/sent state, optional category, reply and forward references |
| `MessageRecipient` | To/CC/BCC address, normalized address, optional internal user, delivery state |
| `MessageAttachment` | Original filename, content type, size, and generated storage name |
| `MessageUserState` | Per-user read, favorite, archive, trash, and permanent-removal states |
| `Category` | Optional message categorization |
| `Notification` | User-specific notification history linked to a message |

Each message can have multiple recipients, attachments and user states. `MessageUserState` is unique per message/user, keeping participant actions independent. `CategoryId` is nullable; drafts remain sender-private. Legacy single-recipient fields support compatibility.

## Security

- Identity password hashing, confirmed-email login, account lockout and secure HTTP-only cookies.
- HMAC-SHA256 verification codes with expiry, attempt limits, resend cooldown and transaction-based concurrency control.
- IP rate limiting, antiforgery validation on explicit POST actions, user-specific message authorization, BCC privacy and authorized attachment downloads.
- File type/content checks, bounded image decoding, profile image re-encoding, persistent Data Protection configuration and explicit trusted proxies.

File validation is not antivirus scanning. Profile image URLs are public; attachments require authorization. Opening a message marks it read through the detail GET action. These controls do not constitute a security-test or production-safety guarantee.

| Upload | Limits |
| --- | --- |
| Attachments | 5 files; 10 MiB each, 15 MiB combined; PDF, PNG, JPG/JPEG, UTF-8 TXT/CSV |
| Image attachments | Matching format; successful first-frame decode; at most 40 million pixels |
| Profile images | 2 MiB; 4096 × 4096 pixels; JPEG/PNG/WEBP; re-encoded as JPEG at quality 85 with a 512-pixel maximum dimension |

## Getting Started

Install the .NET 10 SDK, SQL Server/SQL Server Express, EF Core CLI compatible with **10.0.16**, and Visual Studio 2026 or another compatible editor. An SMTP account with credential-based authentication and TLS is required.

Run these PowerShell examples from the repository root. Complete configuration and database setup below before starting the application.

```powershell
git clone https://github.com/ibrahimbkrr/Mailora.git
cd Mailora
dotnet restore
$project = '.\MYAcademy_IdentityEmailProject\MYAcademy_IdentityEmailProject.csproj'
```

## Configuration

### Development: User Secrets

The project already defines `UserSecretsId`. User Secrets are for local development, not encrypted production storage. Replace placeholders and the SQL instance/database as needed; do not commit credentials or share shell history containing them.
```powershell
# Local SQL Express example: change the instance/database for your machine.
# TrustServerCertificate=True is only for this local development example.
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Server=.\SQLEXPRESS;Database=MailoraDevelopment;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True' --project $project

dotnet user-secrets set 'SmtpSettings:Host' '<SMTP_HOST>' --project $project
dotnet user-secrets set 'SmtpSettings:Port' '587' --project $project
dotnet user-secrets set 'SmtpSettings:Email' '<SMTP_ACCOUNT_EMAIL>' --project $project
dotnet user-secrets set 'SmtpSettings:Password' '<SMTP_PASSWORD_OR_APP_PASSWORD>' --project $project
dotnet user-secrets set 'SmtpSettings:DisplayName' 'Mailora' --project $project
dotnet user-secrets set 'PasswordResetSettings:BaseUrl' 'https://localhost:7245' --project $project
```

SMTP port **587** uses STARTTLS; **465** uses TLS on connect. Other ports are rejected. Enable SMTP AUTH/app passwords where required; SMTP OAuth is not implemented.

`EmailVerificationSettings:SecretKey` requires Base64 encoding of **exactly 32 random bytes**. Generate and store it without printing it:
```powershell
$hmacBytes = New-Object byte[] 32
$hmacRng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try {
    $hmacRng.GetBytes($hmacBytes)
    dotnet user-secrets set 'EmailVerificationSettings:SecretKey' ([Convert]::ToBase64String($hmacBytes)) --project $project
}
finally {
    $hmacRng.Dispose()
    [Array]::Clear($hmacBytes, 0, $hmacBytes.Length)
}
```

Keep the secret stable across restarts/instances; changing it invalidates outstanding codes. Defaults are 10 minutes, 5 failed attempts and a 60-second resend cooldown; all must be positive.

### Production Environment Variables

Use environment variables or your hosting platform's configuration settings; double underscores separate configuration sections.
| Environment variable | Purpose / requirement |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | Set to `Production` for production hosting |
| `AllowedHosts` | Configure the actual permitted hostnames, separated by semicolons |
| `ConnectionStrings__DefaultConnection` | Required production SQL connection; do not reuse machine-specific development configuration |
| `SmtpSettings__Host` | SMTP server hostname |
| `SmtpSettings__Port` | `587` for STARTTLS or `465` for TLS on connect |
| `SmtpSettings__Email` | SMTP login/from account |
| `SmtpSettings__Password` | Provider credential; store securely |
| `SmtpSettings__DisplayName` | Sender display name |
| `EmailVerificationSettings__SecretKey` | Required Base64-encoded 32-byte secret; consistent across instances |
| `EmailVerificationSettings__CodeExpirationMinutes` | Positive code lifetime; default 10 |
| `EmailVerificationSettings__MaxFailedAttempts` | Positive failed-attempt limit; default 5 |
| `EmailVerificationSettings__ResendCooldownSeconds` | Positive resend interval; default 60 |
| `PasswordResetSettings__BaseUrl` | Required public HTTPS base URL; loopback/localhost, user-info, query, and fragment are rejected outside development |
| `StorageSettings__AttachmentsPath` | Required absolute private attachment directory outside the deployment package |
| `StorageSettings__ProfileImagesPath` | Required absolute dedicated profile-image directory outside the deployment package |
| `StorageSettings__DataProtectionKeysPath` | Required absolute private persistent key-ring directory outside the deployment package |
| `ReverseProxySettings__KnownProxies__0` | Optional explicit trusted proxy IP; use subsequent numeric indices for additional addresses |

## Database Migrations

For a new, empty development database, apply the existing history:

```powershell
dotnet ef database update --project .\MYAcademy_IdentityEmailProject\MYAcademy_IdentityEmailProject.csproj -- --environment Development
```

This changes the schema and runs data transformations. Back up existing databases and review migration SQL first; preserve migration history. The maintainer reports no pending EF Core model changes.

`AddMailoraEnhancements` conservatively backfills eligible legacy recipients without resending mail or creating notifications. Historical delivery without supporting evidence remains unknown. Already-applied migrations are not rerun by editing their source.

### Run in Development

```powershell
dotnet dev-certs https --trust
dotnet run --project .\MYAcademy_IdentityEmailProject\MYAcademy_IdentityEmailProject.csproj --launch-profile https
```

The [HTTPS launch profile](MYAcademy_IdentityEmailProject/Properties/launchSettings.json) sets Development at `https://localhost:7245` (HTTP: `http://localhost:5119`). Use HTTPS for secure cookies, or the terminal's HTTPS URL if the profile changes. Register and verify an account; no accounts/categories are automatically seeded, and categories are optional.

Development files default to `App_Data/attachments/` and `wwwroot/uploads/profiles/` within the application project. Data Protection uses framework defaults unless configured. Keep private files and secrets outside `wwwroot`.

## Deployment Requirements

Mailora is shared on GitHub as a personal portfolio and educational project. There is currently no live demo URL. Hosting requires a compatible .NET 10 runtime, SQL Server, an SMTP provider, persistent file storage and WebSocket support for SignalR.

- **Storage:** Outside Development, configure three absolute, separate, non-overlapping, writable persistent paths outside the application content root. Symlink/reparse-point directories are rejected. Attachments and keys must stay outside the public web root; only profile images are served statically.
- **Data Protection:** The custom key ring uses application name `Mailora`. Filesystem persistence does not itself encrypt keys at rest; set restrictive permissions, at-rest protection and protected backups. Keep keys and the application name stable to preserve cookies/reset tokens.
- **Data movement:** Back up database and files together. Stop the app/cleanup worker while copying files, preserving filenames. The worker removes old unreferenced GUID attachment files.
- **Proxy:** Explicit trusted IPs permit one forwarded hop. Blanket `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` is rejected; use verified platform integration or the configured proxy list.
- **Scaling:** Start with one instance. Rate limits are per instance and SignalR has no backplane. Multiple instances need shared files/keys, consistent secrets, notification routing and aggregate rate limiting. Blob Storage, Redis and Azure SignalR Service are not integrated.
- **Runtime:** Framework-dependent hosting needs the matching .NET/ASP.NET Core runtime. Self-contained publishing requires OS/architecture-specific servicing. Linux needs matching SkiaSharp native assets and compatible system libraries; `NoDependencies` does not remove every OS dependency.
- **Public launch:** Review privacy/usage notices, responsible-party contact, retention, deletion and hosting practices before enabling public registration.

The maintainer reports successful restore, Debug and Release builds with zero warnings/errors. Runtime/regression checks and production operation are not documented as verified.

## Author

Developed by **Ibrahim Bakar** · [GitHub](https://github.com/ibrahimbkrr).

## License

No project-level license has been specified or included. Third-party components retain their own licenses and attribution files.
