using WtamuCaptivePortal.Web.Services.Interfaces;

namespace WtamuCaptivePortal.Web.Services;

public sealed class SimulatedUniFiPortalService : INetworkPortalService
{
    private readonly ILogger<SimulatedUniFiPortalService> _logger;

    public SimulatedUniFiPortalService(ILogger<SimulatedUniFiPortalService> logger)
    {
        _logger = logger;
    }

    public Task<NetworkAuthorizationResult> AuthorizeGuestAsync(
        UniFiRequestContext context,
        CancellationToken cancellationToken = default)
    {
        var token = $"unifi_sim_{Guid.NewGuid():N}";

        _logger.LogInformation(
            "[UniFi Simulated Handoff] Authorized guest {Email} at Venue={Venue} | AP={ApMac} | Client={ClientMac} | SSID={Ssid} | RedirectUrl={RedirectUrl} | Token={Token}",
            context.Email,
            context.Venue,
            context.ApMac ?? "unassigned",
            context.ClientMac ?? "unassigned",
            context.Ssid ?? "WT-Guest",
            context.RedirectUrl ?? "none",
            token);

        var result = new NetworkAuthorizationResult(
            IsAuthorized: true,
            NetworkSessionToken: token,
            RedirectUrl: context.RedirectUrl,
            StatusMessage: "Simulated UniFi guest session authorized.");

        return Task.FromResult(result);
    }
}