using Microsoft.EntityFrameworkCore;
using VidPixar.Api.Models;

namespace VidPixar.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }

    public DbSet<Profile> Profiles { get; set; }

    public DbSet<ProfileLink> ProfileLinks { get; set; }

    public DbSet<PortfolioItem> PortfolioItems { get; set; }

    public DbSet<ProfileView> ProfileViews { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User → Profile (one-to-one)
        modelBuilder.Entity<Profile>()
            .HasOne(p => p.User)
            .WithOne()
            .HasForeignKey<Profile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Profile>()
            .HasIndex(p => p.UserId)
            .IsUnique();

        modelBuilder.Entity<Profile>()
            .HasIndex(p => p.Username)
            .IsUnique();

        // Profile → Links (one-to-many)
        modelBuilder.Entity<ProfileLink>()
            .HasOne(l => l.Profile)
            .WithMany(p => p.Links)
            .HasForeignKey(l => l.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        // User → Portfolio (one-to-many)
        modelBuilder.Entity<PortfolioItem>()
            .HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Profile owner → Profile views
        modelBuilder.Entity<ProfileView>()
            .HasOne(v => v.ProfileUser)
            .WithMany()
            .HasForeignKey(v => v.ProfileUserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Viewer → Profile views
        modelBuilder.Entity<ProfileView>()
            .HasOne(v => v.ViewerUser)
            .WithMany()
            .HasForeignKey(v => v.ViewerUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}