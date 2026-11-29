using WtamuCaptivePortal.Web.Services.Interfaces;

namespace WtamuCaptivePortal.Web.Services;

public sealed class MockSalesforceSyncService : ICrmSyncService
{
    private readonly ILogger<MockSalesforceSyncService> _logger;

    public MockSalesforceSyncService(ILogger<MockSalesforceSyncService> logger)
    {
        _logger = logger;
    }

    public Task SyncGuestSessionAsync(
        CrmGuestPayload payload,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[Salesforce Mock CRM Sync] Emitted guest lead payload | SessionId={SessionId} | Email={Email} | Venue={Venue} | AcceptedTermsAtUtc={AcceptedTermsAtUtc:O} | NetworkSessionToken={NetworkSessionToken}",
            payload.SessionId,
            payload.Email,
            payload.Venue,
            payload.AcceptedTermsAtUtc,
            payload.NetworkSessionToken ?? "none");

        return Task.CompletedTask;
    }
}