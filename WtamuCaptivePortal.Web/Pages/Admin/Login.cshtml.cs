using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WtamuCaptivePortal.Web.Data;
using WtamuCaptivePortal.Web.Models;

namespace WtamuCaptivePortal.Web.Pages.Admin;

public class LoginModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(AppDbContext dbContext, ILogger<LoginModel> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    [BindProperty]
    public LoginInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? ErrorMessage { get; set; }

    public class LoginInput
    {
        [Required(ErrorMessage = "Username is required.")]
        [Display(Name = "Username")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;
    }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToPage("/Admin/Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var normalizedUsername = Input.Username.Trim();
        var adminUser = await _dbContext.AdminUsers
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalizedUsername.ToLower());

        if (adminUser is null)
        {
            _logger.LogWarning("Failed admin login attempt for unknown username '{Username}'.", normalizedUsername);
            ErrorMessage = "Invalid username or password.";
            return Page();
        }

        var passwordHasher = new PasswordHasher<AdminUser>();
        var verificationResult = passwordHasher.VerifyHashedPassword(
            adminUser,
            adminUser.PasswordHash,
            Input.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Failed admin login attempt (invalid password) for user '{Username}'.", adminUser.Username);
            ErrorMessage = "Invalid username or password.";
            return Page();
        }

        // Transparently rehash if ASP.NET Core upgrades the default iteration count
        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, Input.Password);
            await _dbContext.SaveChangesAsync();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, adminUser.Id.ToString()),
            new(ClaimTypes.Name, adminUser.Username),
            new(ClaimTypes.Role, "Administrator")
        };

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = false,
            IssuedUtc = DateTimeOffset.UtcNow
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            authProperties);

        _logger.LogInformation("Admin user '{Username}' signed in.", adminUser.Username);

        if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
        {
            return LocalRedirect(ReturnUrl);
        }

        return RedirectToPage("/Admin/Index");
    }
}