using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WtamuCaptivePortal.Web.Data;
using WtamuCaptivePortal.Web.Models;
using WtamuCaptivePortal.Web.Services.Interfaces;

namespace WtamuCaptivePortal.Web.Pages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly IEmailValidationService _emailValidationService;
    private readonly INetworkPortalService _networkPortalService;
    private readonly ICrmSyncService _crmSyncService;

    private const string DefaultVenue = "Buffalo Stadium";

    public IndexModel(
        AppDbContext dbContext,
        IEmailValidationService emailValidationService,
        INetworkPortalService networkPortalService,
        ICrmSyncService crmSyncService)
    {
        _dbContext = dbContext;
        _emailValidationService = emailValidationService;
        _networkPortalService = networkPortalService;
        _crmSyncService = crmSyncService;
    }

    [BindProperty]
    public GuestLoginInput Input { get; set; } = new();

    public bool IsConnected { get; private set; }
    public string? AssignedSessionToken { get; private set; }
    public List<Advertisement> ActiveAds { get; private set; } = new();

    public async Task OnGetAsync(
        [FromQuery] string? venue,
        [FromQuery] string? ap,
        [FromQuery] string? id,
        [FromQuery] string? ssid,
        [FromQuery] string? url,
        CancellationToken cancellationToken = default)
    {
        Input.Venue = NormalizeVenue(venue);
        Input.ApMac = ap;
        Input.ClientMac = id;
        Input.Ssid = ssid;
        Input.RedirectUrl = url;

        await LoadActiveAdsAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Input.Venue = NormalizeVenue(Input.Venue);

        var emailCheck = _emailValidationService.Validate(Input.Email);
        if (!emailCheck.IsValid)
        {
            ModelState.AddModelError("Input.Email", emailCheck.ErrorMessage ?? "Invalid email address.");
        }

        if (!ModelState.IsValid)
        {
            await LoadActiveAdsAsync(cancellationToken);
            return Page();
        }

        var unifiContext = new UniFiRequestContext(
            Email: emailCheck.NormalizedEmail,
            Venue: Input.Venue,
            ApMac: Input.ApMac,
            ClientMac: Input.ClientMac,
            Ssid: Input.Ssid,
            RedirectUrl: Input.RedirectUrl);

        var authResult = await _networkPortalService.AuthorizeGuestAsync(unifiContext, cancellationToken);

        var session = new GuestSession
        {
            Email = emailCheck.NormalizedEmail,
            Venue = Input.Venue,
            AcceptedTerms = Input.AcceptTerms,
            AcceptedTermsAt = DateTime.UtcNow,
            IsValidated = emailCheck.IsValid && authResult.IsAuthorized,
            NetworkSessionToken = authResult.NetworkSessionToken
        };

        _dbContext.GuestSessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _crmSyncService.SyncGuestSessionAsync(
            new CrmGuestPayload(
                SessionId: session.Id,
                Email: session.Email,
                Venue: session.Venue,
                AcceptedTermsAtUtc: session.AcceptedTermsAt,
                NetworkSessionToken: session.NetworkSessionToken),
            cancellationToken);

        Input.Email = emailCheck.NormalizedEmail;
        AssignedSessionToken = authResult.NetworkSessionToken;
        IsConnected = authResult.IsAuthorized;

        await LoadActiveAdsAsync(cancellationToken);
        return Page();
    }

    private async Task LoadActiveAdsAsync(CancellationToken cancellationToken)
    {
        ActiveAds = await _dbContext.Advertisements
            .Where(a => a.IsActive)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    private static string NormalizeVenue(string? venue)
    {
        if (string.IsNullOrWhiteSpace(venue))
        {
            return DefaultVenue;
        }

        var trimmed = venue.Trim();
        return trimmed.Length > 100 ? trimmed[..100] : trimmed;
    }

    public class GuestLoginInput
    {
        [Required(ErrorMessage = "Please enter your email address to connect.")]
        [MaxLength(255)]
        [Display(Name = "Email address")]
        public string Email { get; set; } = string.Empty;

        [MustBeTrue(ErrorMessage = "You must accept the Terms of Service before connecting to the internet.")]
        public bool AcceptTerms { get; set; }

        public string Venue { get; set; } = DefaultVenue;
        public string? ApMac { get; set; }
        public string? ClientMac { get; set; }
        public string? Ssid { get; set; }
        public string? RedirectUrl { get; set; }
    }
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class MustBeTrueAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is bool b && b;
}