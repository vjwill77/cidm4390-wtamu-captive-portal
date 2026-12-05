using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using WtamuCaptivePortal.Web.Data;
using WtamuCaptivePortal.Web.Services;
using WtamuCaptivePortal.Web.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Configure Cookie Authentication for back-office /Admin routes
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin/Login";
        options.LogoutPath = "/Admin/Logout";
        options.AccessDeniedPath = "/Admin/Login";
        options.Cookie.Name = "WtamuCaptivePortal.AdminAuth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// Protect the /Admin folder while allowing anonymous access only to /Admin/Login
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin");
    options.Conventions.AllowAnonymousToPage("/Admin/Login");
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register PBI 4 decoupled domain and integration services
builder.Services.AddScoped<IEmailValidationService, EmailValidationService>();
builder.Services.AddScoped<INetworkPortalService, SimulatedUniFiPortalService>();
builder.Services.AddScoped<ICrmSyncService, MockSalesforceSyncService>();

var app = builder.Build();

// Seed default administrator account with salted PasswordHasher<AdminUser> hash
await DbInitializer.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();