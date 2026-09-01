namespace VidPixar.Api.Models;

public class ProfileLink
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Was ProfileId before — now points straight at the User it belongs to.
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Label { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}