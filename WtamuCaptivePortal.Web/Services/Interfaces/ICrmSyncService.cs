namespace WtamuCaptivePortal.Web.Services.Interfaces;

public interface ICrmSyncService
{
    Task SyncGuestSessionAsync(
        CrmGuestPayload payload,
        CancellationToken cancellationToken = default);
}

public sealed record CrmGuestPayload(
    int SessionId,
    string Email,
    string Venue,
    DateTime AcceptedTermsAtUtc,
    string? NetworkSessionToken);