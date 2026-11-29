namespace WtamuCaptivePortal.Web.Services.Interfaces;

public interface INetworkPortalService
{
    Task<NetworkAuthorizationResult> AuthorizeGuestAsync(
        UniFiRequestContext context,
        CancellationToken cancellationToken = default);
}

public sealed record UniFiRequestContext(
    string Email,
    string Venue,
    string? ApMac,
    string? ClientMac,
    string? Ssid,
    string? RedirectUrl);

public sealed record NetworkAuthorizationResult(
    bool IsAuthorized,
    string NetworkSessionToken,
    string? RedirectUrl,
    string StatusMessage);