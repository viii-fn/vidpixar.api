namespace VidPixar.Api.Models;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = "Client";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? Country { get; set; }
    public DateTime? LastSeenAt { get; set; }

    // Moved here from the now-deleted Profile entity. Living directly on
    // User means there's no longer a second row that can be "missing" —
    // every logged-in user already has one of these, always, from the
    // moment they register. The 404-then-upsert problem GPT was about to
    // solve doesn't exist anymore once this merge is done.

    // Nullable and unique — null until the user picks one (can't default
    // it to something like DisplayName automatically without risking a
    // uniqueness collision on registration).
    public string? Username { get; set; }
    public string? Bio { get; set; }
    public string? ProfileImageUrl { get; set; }
    public DateTime? ProfileUpdatedAt { get; set; }

    // Child collections — EF Core wires these up via the FK on the
    // "many" side (ProfileLink.UserId, PortfolioItem.UserId below).
    public ICollection<ProfileLink> Links { get; set; } = new List<ProfileLink>();
    public ICollection<PortfolioItem> PortfolioItems { get; set; } = new List<PortfolioItem>();
}