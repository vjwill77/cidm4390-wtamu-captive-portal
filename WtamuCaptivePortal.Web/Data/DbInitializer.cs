using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WtamuCaptivePortal.Web.Models;

namespace WtamuCaptivePortal.Web.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await context.Database.MigrateAsync();

        if (!await context.AdminUsers.AnyAsync())
        {
            var passwordHasher = new PasswordHasher<AdminUser>();
            var defaultAdmin = new AdminUser
            {
                Username = "admin",
                CreatedAt = DateTime.UtcNow
            };

            defaultAdmin.PasswordHash = passwordHasher.HashPassword(defaultAdmin, "WtamuAdmin2026!");

            context.AdminUsers.Add(defaultAdmin);
            await context.SaveChangesAsync();
        }
    }
}