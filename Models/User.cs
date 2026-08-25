namespace VidPixar.Api.Models;   // Declares which logical group this class belongs to,
                                   // matching the folder it lives in (Models/).

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = "Client";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // New fields for the admin dashboard:

    // Nullable — older users created before this feature existed will
    // have NULL here until they next log in and it gets backfilled.
    public string? Country { get; set; }

    // Updated by the heartbeat endpoint below, NOT by login alone —
    // login only proves someone signed in once; this proves the app
    // is still open in their browser right now.
    public DateTime? LastSeenAt { get; set; }
}