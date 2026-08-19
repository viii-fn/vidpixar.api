using Microsoft.EntityFrameworkCore;  // Gives access to DbContext, DbSet, etc.
using VidPixar.Api.Models;            // Gives access to the User class.

namespace VidPixar.Api.Data;

// Inherits from DbContext (EF Core's base class representing a session/
// connection to the database). Inheriting means we get all of DbContext's
// built-in behavior for free — we're extending it, not writing it from scratch.
public class AppDbContext : DbContext
{
    // Constructor: whatever creates an AppDbContext must pass in "options"
    // (holding the connection string). ": base(options)" forwards that up
    // to the parent DbContext class so it knows how to actually connect.
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // THE key line: tells EF Core "there's a table called Users, and each
    // row maps to a User object." This is what makes _context.Users.Add(...)
    // possible later, instead of writing raw SQL by hand.
    public DbSet<User> Users { get; set; }
}