namespace VidPixar.Api.DTOs;

public class ProfileDto
{
    public string Username { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? ProfileImageUrl { get; set; }

    public List<ProfileLinkDto> Links { get; set; } = new();
    public List<PortfolioItemDto> PortfolioItems { get; set; } = new();
}

public class UpdateProfileDto
{
    public string Username { get; set; } = string.Empty;
    public string? DisplayName { get; set; } // new
    public string? Bio { get; set; }
    public string? ProfileImageUrl { get; set; }
}

public class ProfileLinkDto
{
    public string Label { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class AddProfileLinkDto
{
    public string Label { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class PortfolioItemDto
{
    public string MediaUrl { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
}

public class AddPortfolioItemDto
{
    public string MediaUrl { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
}