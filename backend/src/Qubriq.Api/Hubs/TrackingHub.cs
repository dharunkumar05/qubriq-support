using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Qubriq.Api.Hubs;

[Authorize]
public class TrackingHub : Hub
{
}
