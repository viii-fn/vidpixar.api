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

    // GET: /api/profile/me
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<ProfileDto>> GetMyProfile()
    {
        var userId = GetUserId();

        var profile = await _context.Profiles
            .Include(p => p.Links)
            .Include(p => p.PortfolioItems)
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (profile == null)
            return NotFound(new { message = "Profile not found." });

        return Ok(ToDto(profile));
    }

    // PUT: /api/profile/me
    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<ProfileDto>> UpdateMyProfile(
        UpdateProfileDto dto)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(dto.Username))
            return BadRequest(new { message = "Username is required." });

        var username = dto.Username.Trim();

        if (username.Length < 3 || username.Length > 30)
            return BadRequest(new
            {
                message = "Username must be between 3 and 30 characters."
            });

        var usernameTaken = await _context.Profiles
            .AnyAsync(p =>
                p.Username == username &&
                p.UserId != userId);

        if (usernameTaken)
            return Conflict(new
            {
                message = "That username is already taken."
            });

        var profile = await _context.Profiles
            .Include(p => p.Links)
            .Include(p => p.PortfolioItems)
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (profile == null)
            return NotFound(new { message = "Profile not found." });

        profile.Username = username;
        profile.Bio = dto.Bio?.Trim();
        profile.ProfileImageUrl = dto.ProfileImageUrl?.Trim();
        profile.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(ToDto(profile));
    }

    // POST: /api/profile/me/links
    [Authorize]
    [HttpPost("me/links")]
    public async Task<ActionResult<ProfileLinkDto>> AddLink(
        AddProfileLinkDto dto)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(dto.Label) ||
            string.IsNullOrWhiteSpace(dto.Url))
        {
            return BadRequest(new
            {
                message = "Label and URL are required."
            });
        }

        if (!Uri.TryCreate(dto.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp &&
             uri.Scheme != Uri.UriSchemeHttps))
        {
            return BadRequest(new
            {
                message = "Please provide a valid HTTP or HTTPS URL."
            });
        }

        var profile = await _context.Profiles
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (profile == null)
            return NotFound(new { message = "Profile not found." });

        var link = new ProfileLink
        {
            ProfileId = profile.Id,
            Label = dto.Label.Trim(),
            Url = dto.Url.Trim(),
            SortOrder = dto.SortOrder
        };

        _context.ProfileLinks.Add(link);
        await _context.SaveChangesAsync();

        return Ok(new ProfileLinkDto
        {
            Label = link.Label,
            Url = link.Url,
            SortOrder = link.SortOrder
        });
    }

    // DELETE: /api/profile/me/links/{id}
    [Authorize]
    [HttpDelete("me/links/{id:guid}")]
    public async Task<IActionResult> DeleteLink(Guid id)
    {
        var userId = GetUserId();

        var link = await _context.ProfileLinks
            .Include(l => l.Profile)
            .FirstOrDefaultAsync(l =>
                l.Id == id &&
                l.Profile.UserId == userId);

        if (link == null)
            return NotFound(new { message = "Link not found." });

        _context.ProfileLinks.Remove(link);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // POST: /api/profile/me/portfolio
    [Authorize]
    [HttpPost("me/portfolio")]
    public async Task<ActionResult<PortfolioItemDto>> AddPortfolioItem(
        AddPortfolioItemDto dto)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(dto.MediaUrl))
            return BadRequest(new
            {
                message = "Media URL is required."
            });

        if (!Uri.TryCreate(dto.MediaUrl, UriKind.Absolute, out var mediaUri) ||
            (mediaUri.Scheme != Uri.UriSchemeHttp &&
             mediaUri.Scheme != Uri.UriSchemeHttps))
        {
            return BadRequest(new
            {
                message = "Please provide a valid media URL."
            });
        }

        var profileExists = await _context.Profiles
            .AnyAsync(p => p.UserId == userId);

        if (!profileExists)
            return NotFound(new { message = "Profile not found." });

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

    // DELETE: /api/profile/me/portfolio/{id}
    [Authorize]
    [HttpDelete("me/portfolio/{id:guid}")]
    public async Task<IActionResult> DeletePortfolioItem(Guid id)
    {
        var userId = GetUserId();

        var item = await _context.PortfolioItems
            .FirstOrDefaultAsync(p =>
                p.Id == id &&
                p.UserId == userId);

        if (item == null)
            return NotFound(new
            {
                message = "Portfolio item not found."
            });

        _context.PortfolioItems.Remove(item);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // GET: /api/profile/{username}
    [HttpGet("{username}")]
    public async Task<ActionResult<ProfileDto>> GetPublicProfile(
        string username)
    {
        var profile = await _context.Profiles
            .Include(p => p.Links)
            .Include(p => p.PortfolioItems)
            .FirstOrDefaultAsync(p => p.Username == username);

        if (profile == null)
            return NotFound(new { message = "Profile not found." });

        return Ok(ToDto(profile));
    }

    private Guid GetUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(userId, out var id))
            throw new UnauthorizedAccessException();

        return id;
    }

    private static ProfileDto ToDto(Profile profile)
    {
        return new ProfileDto
        {
            Username = profile.Username,
            Bio = profile.Bio,
            ProfileImageUrl = profile.ProfileImageUrl,

            Links = profile.Links
                .OrderBy(l => l.SortOrder)
                .Select(l => new ProfileLinkDto
                {
                    Label = l.Label,
                    Url = l.Url,
                    SortOrder = l.SortOrder
                })
                .ToList(),

            PortfolioItems = profile.PortfolioItems
                .OrderBy(p => p.SortOrder)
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