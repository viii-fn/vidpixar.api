namespace VidPixar.Api.Models;

public class ProfileView
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProfileUserId { get; set; }

    public Guid? ViewerUserId { get; set; }

    public DateTime ViewedAt { get; set; } = DateTime.UtcNow;

    public User ProfileUser { get; set; } = null!;

    public User? ViewerUser { get; set; }
}