namespace VidPixar.Api.Models;

public class Post
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AuthorId { get; set; }
    public User Author { get; set; } = null!;

    public string Caption { get; set; } = string.Empty;

    // Image upload is "coming soon" — this field exists now so no future
    // migration is needed to add it, it's just always null until that
    // feature ships.
    public string? ImageUrl { get; set; }

    public string? VideoLink { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PostLike> Likes { get; set; } = new List<PostLike>();
}
