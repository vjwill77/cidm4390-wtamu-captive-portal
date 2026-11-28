using Microsoft.EntityFrameworkCore;
using WtamuCaptivePortal.Web.Models;

namespace WtamuCaptivePortal.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<GuestSession> GuestSessions => Set<GuestSession>();
    public DbSet<Advertisement> Advertisements => Set<Advertisement>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AdminUser>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<GuestSession>()
            .HasIndex(g => g.Venue);
    }
}