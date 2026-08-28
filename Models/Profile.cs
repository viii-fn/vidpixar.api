namespace VidPixar.Api.Models;

public class Profile
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string? Bio { get; set; }

    public string? ProfileImageUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;

    public ICollection<ProfileLink> Links { get; set; } = new List<ProfileLink>();

    public ICollection<PortfolioItem> PortfolioItems { get; set; } = new List<PortfolioItem>();
}