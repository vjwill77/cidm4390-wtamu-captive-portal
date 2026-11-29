namespace WtamuCaptivePortal.Web.Services.Interfaces;

public interface IEmailValidationService
{
    EmailValidationResult Validate(string? email);
}

public sealed record EmailValidationResult(
    bool IsValid,
    string NormalizedEmail,
    string? ErrorMessage = null);