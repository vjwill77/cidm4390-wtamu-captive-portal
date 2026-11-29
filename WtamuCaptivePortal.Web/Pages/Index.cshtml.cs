using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WtamuCaptivePortal.Web.Data;
using WtamuCaptivePortal.Web.Models;

namespace WtamuCaptivePortal.Web.Pages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private const string DefaultVenue = "Buffalo Stadium";

    public IndexModel(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [BindProperty]
    public GuestLoginInput Input { get; set; } = new();

    public bool IsConnected { get; private set; }

    public void OnGet([FromQuery] string? venue)
    {
        Input.Venue = NormalizeVenue(venue);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Input.Venue = NormalizeVenue(Input.Venue);

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var session = new GuestSession
        {
            Email = Input.Email.Trim(),
            Venue = Input.Venue,
            AcceptedTerms = Input.AcceptTerms,
            AcceptedTermsAt = DateTime.UtcNow
        };

        _dbContext.GuestSessions.Add(session);
        await _dbContext.SaveChangesAsync();

        IsConnected = true;
        return Page();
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
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [MaxLength(255)]
        [Display(Name = "Email address")]
        public string Email { get; set; } = string.Empty;

        [MustBeTrue(ErrorMessage = "You must accept the Terms of Service before connecting to the internet.")]
        public bool AcceptTerms { get; set; }

        public string Venue { get; set; } = DefaultVenue;
    }
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class MustBeTrueAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is bool b && b;
}