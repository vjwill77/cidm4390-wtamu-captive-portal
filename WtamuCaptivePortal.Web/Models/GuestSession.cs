using System.ComponentModel.DataAnnotations;

namespace WtamuCaptivePortal.Web.Models;

public class GuestSession
{
    public int Id { get; set; }

    [Required, EmailAddress, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Venue { get; set; } = "Buffalo Stadium";

    public bool AcceptedTerms { get; set; }

    public DateTime AcceptedTermsAt { get; set; } = DateTime.UtcNow;

    public bool IsValidated { get; set; }

    [MaxLength(128)]
    public string? NetworkSessionToken { get; set; }
}