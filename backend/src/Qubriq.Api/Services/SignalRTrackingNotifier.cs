using Microsoft.AspNetCore.SignalR;
using Qubriq.Api.Hubs;
using Qubriq.Application.Tracking.Dtos;
using Qubriq.Application.Tracking.Interfaces;

namespace Qubriq.Api.Services;

public class SignalRTrackingNotifier : ITrackingNotifier
{
    private readonly IHubContext<TrackingHub> _hub;

    public SignalRTrackingNotifier(IHubContext<TrackingHub> hub)
    {
        _hub = hub;
    }

    public Task BroadcastGpsAsync(GpsPingDto ping, CancellationToken ct = default) =>
        _hub.Clients.All.SendAsync("ReceiveGpsUpdate", ping, ct);

    public Task BroadcastTimelineAsync(ShipmentTimelineEventDto evt, CancellationToken ct = default) =>
        _hub.Clients.All.SendAsync("ReceiveTimelineUpdate", evt, ct);
}
