namespace VidPixar.Api.Models;

public class ProfileLink
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProfileId { get; set; }

    public string Label { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public Profile Profile { get; set; } = null!;
}