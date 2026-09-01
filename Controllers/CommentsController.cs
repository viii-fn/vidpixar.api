using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VidPixar.Api.Data;
using VidPixar.Api.DTOs;
using VidPixar.Api.Models;

namespace VidPixar.Api.Controllers;

[ApiController]
[Route("api/posts/{postId:guid}/comments")]
public class CommentsController : ControllerBase
{
    private readonly AppDbContext _context;

    public CommentsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<CommentDto>>> GetComments(Guid postId)
    {
        var postExists = await _context.Posts
            .AnyAsync(p => p.Id == postId);

        if (!postExists)
            return NotFound(new { message = "Post not found." });

        var comments = await _context.Comments
            .Where(c => c.PostId == postId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentDto
            {
                Id = c.Id,
                PostId = c.PostId,
                AuthorUsername = c.User.Username ?? string.Empty,
                AuthorDisplayName = c.User.DisplayName,
                AuthorProfileImageUrl = c.User.ProfileImageUrl,
                Text = c.Text,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();

        return Ok(comments);
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<CommentDto>> CreateComment(
        Guid postId,
        CreateCommentDto dto)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(dto.Text))
            return BadRequest(new { message = "Comment cannot be empty." });

        var text = dto.Text.Trim();

        if (text.Length > 500)
            return BadRequest(new { message = "Comment cannot exceed 500 characters." });

        var postExists = await _context.Posts
            .AnyAsync(p => p.Id == postId);

        if (!postExists)
            return NotFound(new { message = "Post not found." });

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
            return Unauthorized();

        var comment = new Comment
        {
            PostId = postId,
            UserId = userId,
            Text = text
        };

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        return Ok(new CommentDto
        {
            Id = comment.Id,
            PostId = comment.PostId,
            AuthorUsername = user.Username ?? string.Empty,
            AuthorDisplayName = user.DisplayName,
            AuthorProfileImageUrl = user.ProfileImageUrl,
            Text = comment.Text,
            CreatedAt = comment.CreatedAt
        });
    }

    [Authorize]
    [HttpDelete("{commentId:guid}")]
    public async Task<IActionResult> DeleteComment(
        Guid postId,
        Guid commentId)
    {
        var userId = GetUserId();

        var comment = await _context.Comments
            .FirstOrDefaultAsync(c =>
                c.Id == commentId &&
                c.PostId == postId &&
                c.UserId == userId);

        if (comment == null)
            return NotFound(new { message = "Comment not found." });

        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private Guid GetUserId()
    {
        var userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userId, out var id))
            throw new UnauthorizedAccessException();

        return id;
    }
}
