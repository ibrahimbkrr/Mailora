using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
namespace MYAcademy_IdentityEmailProject.Hubs;
[Authorize]
public class NotificationHub : Hub
{
    // Identity's NameIdentifier is SignalR's default user identifier.
    // No client-callable group subscription or broadcast methods.
}
