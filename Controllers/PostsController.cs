using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VidPixar.Api.Data;
using VidPixar.Api.DTOs;
using VidPixar.Api.Models;

namespace VidPixar.Api.Controllers;

[ApiController]
[Route("api/posts")]
public class PostsController : ControllerBase
{
    private readonly AppDbContext _context;

    public PostsController(AppDbContext context)
    {
        _context = context;
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<PostDto>> CreatePost(CreatePostDto dto)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(dto.Caption) && string.IsNullOrWhiteSpace(dto.VideoLink))
                return BadRequest(new { message = "A post needs a caption or a video link." });

        if (dto.Caption?.Trim().Length > 700)
            return BadRequest(new { message = "Caption cannot exceed 700 characters." });

        var post = new Post
        {
            AuthorId = userId,
            Caption = dto.Caption?.Trim() ?? string.Empty,
            VideoLink = dto.VideoLink?.Trim()
        };

        _context.Posts.Add(post);
        await _context.SaveChangesAsync();

        var author = await _context.Users.FindAsync(userId);

        return Ok(new PostDto
        {
            Id = post.Id,
            AuthorUsername = author!.Username ?? string.Empty,
            AuthorDisplayName = author.DisplayName,
            AuthorProfileImageUrl = author.ProfileImageUrl,
            Caption = post.Caption,
            VideoLink = post.VideoLink,
            CreatedAt = post.CreatedAt,
            LikeCount = 0,
            LikedByMe = false,
            CommentCount = 0
        });
    }

    // Feed is public — no [Authorize] — but still needs to know who's
    // asking, IF anyone, so it can mark which posts they've liked.
    // GetUserIdOrNull (below) handles both logged-in and anonymous callers.
    [HttpGet]
    public async Task<ActionResult<List<PostDto>>> GetFeed()
    {
        var userId = GetUserIdOrNull();

        var posts = await _context.Posts
            .Include(p => p.Author)
            .Include(p => p.Likes)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PostDto
            {
                Id = p.Id,
                AuthorUsername = p.Author.Username ?? string.Empty,
                AuthorDisplayName = p.Author.DisplayName,
                AuthorProfileImageUrl = p.Author.ProfileImageUrl,
                Caption = p.Caption,
                VideoLink = p.VideoLink,
                CreatedAt = p.CreatedAt,
                LikeCount = p.Likes.Count,
                CommentCount = p.Comments.Count,
                LikedByMe = userId != null && p.Likes.Any(l => l.UserId == userId)
            })
            .ToListAsync();

        return Ok(posts);
    }

    [Authorize]
    [HttpPost("{id:guid}/like")]
    public async Task<IActionResult> LikePost(Guid id)
    {
        var userId = GetUserId();

        var alreadyLiked = await _context.PostLikes
            .AnyAsync(l => l.PostId == id && l.UserId == userId);

        if (alreadyLiked) return Ok(); // idempotent — liking twice isn't an error, just a no-op

        var postExists = await _context.Posts.AnyAsync(p => p.Id == id);
        if (!postExists) return NotFound();

        _context.PostLikes.Add(new PostLike { PostId = id, UserId = userId });
        await _context.SaveChangesAsync();

        return Ok();
    }

    [Authorize]
    [HttpDelete("{id:guid}/like")]
    public async Task<IActionResult> UnlikePost(Guid id)
    {
        var userId = GetUserId();

        var like = await _context.PostLikes
            .FirstOrDefaultAsync(l => l.PostId == id && l.UserId == userId);

        if (like == null) return Ok(); // already not liked — also a no-op, not an error

        _context.PostLikes.Remove(like);
        await _context.SaveChangesAsync();

        return Ok();
    }

    private Guid GetUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userId, out var id)) throw new UnauthorizedAccessException();
        return id;
    }

    private Guid? GetUserIdOrNull()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(userId, out var id) ? id : null;
    }
}
