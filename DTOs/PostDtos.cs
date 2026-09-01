namespace VidPixar.Api.DTOs;

public class CreatePostDto
{
    public string Caption { get; set; } = string.Empty;
    public string? VideoLink { get; set; }
}

public class PostDto
{
    public Guid Id { get; set; }
    public string AuthorUsername { get; set; } = string.Empty;
    public string AuthorDisplayName { get; set; } = string.Empty;
    public string? AuthorProfileImageUrl { get; set; }
    public string Caption { get; set; } = string.Empty;
    public string? VideoLink { get; set; }
    public DateTime CreatedAt { get; set; }
    public int LikeCount { get; set; }
    public bool LikedByMe { get; set; }
}
