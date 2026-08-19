namespace VidPixar.Api.Models;   // Declares which logical group this class belongs to,
                                   // matching the folder it lives in (Models/).

public class User
{
    // Guid = a 128-bit random-ish unique ID. Safer than auto-incrementing
    // integers for anything public-facing (harder to guess/enumerate).
    public Guid Id { get; set; } = Guid.NewGuid();

    // string.Empty as a default (instead of null) avoids null-reference bugs
    // later when code assumes Email is always a usable string.
    public string Email { get; set; } = string.Empty;

    // Never store a raw password — this holds the HASHED version only,
    // produced by a hashing library when we write the register endpoint.
    public string PasswordHash { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    // Plain string for now ("Client" or "Creator"). Could become an enum
    // later for stricter typing, but keeping it simple for the first pass.
    public string Role { get; set; } = "Client";

    // Always store UTC, never local time — avoids timezone bugs down the line.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}