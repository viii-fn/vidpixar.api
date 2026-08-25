using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VidPixar.Api.Data;

namespace VidPixar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _context;

    public AdminController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _context.Users
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new
            {
                u.Email,
                u.DisplayName,
                u.Country,
                u.CreatedAt,
                u.LastSeenAt,
                IsOnline = u.LastSeenAt.HasValue &&
                           u.LastSeenAt.Value > DateTime.UtcNow.AddMinutes(-2)
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var signupDates = await _context.Users
            .Select(u => u.CreatedAt)
            .ToListAsync();

        var signupsPerDay = signupDates
            .GroupBy(d => d.Date)
            .OrderBy(g => g.Key)
            .Select(g => new { Date = g.Key.ToString("yyyy-MM-dd"), Count = g.Count() })
            .ToList();

        var onlineCount = await _context.Users
            .CountAsync(u => u.LastSeenAt.HasValue &&
                              u.LastSeenAt.Value > DateTime.UtcNow.AddMinutes(-2));

        return Ok(new
        {
            totalSignups = signupDates.Count,
            onlineNow = onlineCount,
            signupsPerDay
        });
    }
}