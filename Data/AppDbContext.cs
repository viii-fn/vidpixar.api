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
    public DbSet<ProfileLink> ProfileLinks { get; set; }
    public DbSet<PortfolioItem> PortfolioItems { get; set; }
    public DbSet<ProfileView> ProfileViews { get; set; }
    public DbSet<Post> Posts { get; set; }
    public DbSet<PostLike> PostLikes { get; set; }
    public DbSet<Comment> Comments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Username uniqueness — moved from Profile onto User directly.
        // Postgres treats multiple NULLs as distinct (not equal to each
        // other) in a unique index, so this doesn't block two users who
        // both haven't picked a username yet.
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        // User → Links (one-to-many). Was Profile → Links before.
        modelBuilder.Entity<ProfileLink>()
            .HasOne(l => l.User)
            .WithMany(u => u.Links)
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // User → Portfolio (one-to-many). Same shape as before, just now
        // explicitly wired to the User.PortfolioItems collection instead
        // of an empty WithMany() with no navigation back.
        modelBuilder.Entity<PortfolioItem>()
            .HasOne(p => p.User)
            .WithMany(u => u.PortfolioItems)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Untouched — ProfileView was already pointing at User, not Profile.
        modelBuilder.Entity<ProfileView>()
            .HasOne(v => v.ProfileUser)
            .WithMany()
            .HasForeignKey(v => v.ProfileUserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProfileView>()
            .HasOne(v => v.ViewerUser)
            .WithMany()
            .HasForeignKey(v => v.ViewerUserId)
            .OnDelete(DeleteBehavior.SetNull);

        // A user can only like a given post once — this is what makes "like"
        // idempotent rather than stacking duplicate likes per click.
        modelBuilder.Entity<PostLike>()
            .HasIndex(l => new { l.PostId, l.UserId })
            .IsUnique();

        // User → Comments
        modelBuilder.Entity<Comment>()
            .HasOne(c => c.Post)
            .WithMany(p => p.Comments)     // tell EF this IS the Post.Comments collection
            .HasForeignKey(c => c.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Comment>()
            .HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}