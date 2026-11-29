using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using WtamuCaptivePortal.Web.Services.Interfaces;

namespace WtamuCaptivePortal.Web.Services;

public sealed class EmailValidationService : IEmailValidationService
{
    private static readonly EmailAddressAttribute EmailAttribute = new();

    private static readonly HashSet<string> BlockedDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "example.com",
        "example.org",
        "example.net",
        "test.com",
        "fake.com",
        "invalid.com",
        "localhost",
        "mailinator.com",
        "tempmail.com",
        "temp-mail.org",
        "10minutemail.com",
        "guerrillamail.com",
        "throwawaymail.com",
        "yopmail.com",
        "trashmail.com",
        "dispostable.com",
        "getnada.com"
    };

    public EmailValidationResult Validate(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return new EmailValidationResult(
                false,
                string.Empty,
                "Please enter your email address to connect.");
        }

        var normalized = email.Trim().ToLowerInvariant();

        if (!EmailAttribute.IsValid(normalized) || !TryParseDomain(normalized, out var domain))
        {
            return new EmailValidationResult(
                false,
                normalized,
                "Please enter a valid email address.");
        }

        if (IsBlockedDomain(domain))
        {
            return new EmailValidationResult(
                false,
                normalized,
                "Disposable or test email addresses are not permitted on the guest network. Please use a valid personal or organization email address.");
        }

        return new EmailValidationResult(true, normalized);
    }

    private static bool TryParseDomain(string email, out string domain)
    {
        domain = string.Empty;
        try
        {
            var address = new MailAddress(email);
            if (address.Address != email || !address.Host.Contains('.'))
            {
                return false;
            }

            domain = address.Host;
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsBlockedDomain(string domain)
    {
        if (BlockedDomains.Contains(domain))
        {
            return true;
        }

        foreach (var blocked in BlockedDomains)
        {
            if (domain.EndsWith("." + blocked, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}