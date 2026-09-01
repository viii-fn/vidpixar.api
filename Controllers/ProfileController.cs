using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VidPixar.Api.Data;
using VidPixar.Api.DTOs;
using VidPixar.Api.Models;

namespace VidPixar.Api.Controllers;

[ApiController]
[Route("api/profile")]
public class ProfileController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProfileController(AppDbContext context)
    {
        _context = context;
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<ProfileDto>> GetMyProfile()
    {
        var userId = GetUserId();

        // No more "profile not found" branch — the User row is guaranteed
        // to exist for anyone holding a valid token, since it's the same
        // row that was created at registration.
        var user = await _context.Users
            .Include(u => u.Links)
            .Include(u => u.PortfolioItems)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return NotFound(); // only possible if the account was deleted mid-session

        return Ok(ToDto(user));
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<ProfileDto>> UpdateMyProfile(UpdateProfileDto dto)
    {
        var userId = GetUserId();

        var user = await _context.Users
            .Include(u => u.Links)
            .Include(u => u.PortfolioItems)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return NotFound();

        // Username is now OPTIONAL on every save — only touched if the
        // caller actually sent one. This lets someone update just their
        // bio or display name without being forced to set a username
        // at the same time.
        if (!string.IsNullOrWhiteSpace(dto.Username))
        {
            var username = dto.Username.Trim();

            if (username.Length < 3 || username.Length > 30)
                return BadRequest(new { message = "Username must be between 3 and 30 characters." });

            var usernameTaken = await _context.Users
                .AnyAsync(u => u.Username == username && u.Id != userId);

            if (usernameTaken)
                return Conflict(new { message = "That username is already taken." });

            user.Username = username;
        }
        // If dto.Username was blank, user.Username is left exactly as it was.

        user.DisplayName = string.IsNullOrWhiteSpace(dto.DisplayName) ? user.DisplayName : dto.DisplayName.Trim();
        user.Bio = dto.Bio?.Trim();
        user.ProfileImageUrl = dto.ProfileImageUrl?.Trim();
        user.ProfileUpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(ToDto(user));
    }

    [Authorize]
    [HttpPost("me/links")]
    public async Task<ActionResult<ProfileLinkDto>> AddLink(AddProfileLinkDto dto)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(dto.Label) || string.IsNullOrWhiteSpace(dto.Url))
            return BadRequest(new { message = "Label and URL are required." });

        if (!Uri.TryCreate(dto.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return BadRequest(new { message = "Please provide a valid HTTP or HTTPS URL." });

        var link = new ProfileLink
        {
            UserId = userId, // was ProfileId — no lookup needed first, since
                              // the user's own ID from the JWT IS the FK now
            Label = dto.Label.Trim(),
            Url = dto.Url.Trim(),
            SortOrder = dto.SortOrder
        };

        _context.ProfileLinks.Add(link);
        await _context.SaveChangesAsync();

        return Ok(new ProfileLinkDto { Label = link.Label, Url = link.Url, SortOrder = link.SortOrder });
    }

    [Authorize]
    [HttpDelete("me/links/{id:guid}")]
    public async Task<IActionResult> DeleteLink(Guid id)
    {
        var userId = GetUserId();

        // Ownership check simplified: no more joining through Profile —
        // just compare the link's own UserId directly.
        var link = await _context.ProfileLinks
            .FirstOrDefaultAsync(l => l.Id == id && l.UserId == userId);

        if (link == null) return NotFound(new { message = "Link not found." });

        _context.ProfileLinks.Remove(link);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize]
    [HttpPost("me/portfolio")]
    public async Task<ActionResult<PortfolioItemDto>> AddPortfolioItem(AddPortfolioItemDto dto)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(dto.MediaUrl))
            return BadRequest(new { message = "Media URL is required." });

        if (!Uri.TryCreate(dto.MediaUrl, UriKind.Absolute, out var mediaUri) ||
            (mediaUri.Scheme != Uri.UriSchemeHttp && mediaUri.Scheme != Uri.UriSchemeHttps))
            return BadRequest(new { message = "Please provide a valid media URL." });

        var item = new PortfolioItem
        {
            UserId = userId,
            MediaUrl = dto.MediaUrl.Trim(),
            ThumbnailUrl = dto.ThumbnailUrl?.Trim(),
            Title = dto.Title?.Trim(),
            Description = dto.Description?.Trim(),
            SortOrder = dto.SortOrder
        };

        _context.PortfolioItems.Add(item);
        await _context.SaveChangesAsync();

        return Ok(new PortfolioItemDto
        {
            MediaUrl = item.MediaUrl,
            ThumbnailUrl = item.ThumbnailUrl,
            Title = item.Title,
            Description = item.Description,
            SortOrder = item.SortOrder
        });
    }

    [Authorize]
    [HttpDelete("me/portfolio/{id:guid}")]
    public async Task<IActionResult> DeletePortfolioItem(Guid id)
    {
        var userId = GetUserId();

        var item = await _context.PortfolioItems
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);

        if (item == null) return NotFound(new { message = "Portfolio item not found." });

        _context.PortfolioItems.Remove(item);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{username}")]
    public async Task<ActionResult<ProfileDto>> GetPublicProfile(string username)
    {
        var user = await _context.Users
            .Include(u => u.Links)
            .Include(u => u.PortfolioItems)
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user == null) return NotFound(new { message = "Profile not found." });

        return Ok(ToDto(user));
    }

    private Guid GetUserId()
    {
        // Kept both fallbacks exactly as GPT had them — harmless
        // belt-and-suspenders even though our TokenService only ever
        // issues the short "sub" claim, not the ClaimTypes.NameIdentifier
        // long-form URI.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userId, out var id))
            throw new UnauthorizedAccessException();

        return id;
    }

    private static ProfileDto ToDto(User user)
    {
        return new ProfileDto
        {
            Username = user.Username ?? string.Empty,
            Bio = user.Bio,
            ProfileImageUrl = user.ProfileImageUrl,
            Links = user.Links.OrderBy(l => l.SortOrder)
                .Select(l => new ProfileLinkDto { Label = l.Label, Url = l.Url, SortOrder = l.SortOrder })
                .ToList(),
            PortfolioItems = user.PortfolioItems.OrderBy(p => p.SortOrder)
                .Select(p => new PortfolioItemDto
                {
                    MediaUrl = p.MediaUrl,
                    ThumbnailUrl = p.ThumbnailUrl,
                    Title = p.Title,
                    Description = p.Description,
                    SortOrder = p.SortOrder
                })
                .ToList()
        };
    }
}