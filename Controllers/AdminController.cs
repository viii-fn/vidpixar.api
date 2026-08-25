using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VidPixar.Api.Data;

namespace VidPixar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")] // blocks this ENTIRE controller unless the
                               // JWT's role claim is exactly "Admin" —
                               // set that manually on your own row in
                               // Supabase's Table Editor before testing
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
                // Computed here rather than stored — "online" is a
                // moving target (true one minute, false the next), so
                // it should always be derived fresh, never saved as a
                // fact in the database.
                IsOnline = u.LastSeenAt.HasValue &&
                           u.LastSeenAt.Value > DateTime.UtcNow.AddMinutes(-2)
            })
            .ToListAsync();

        return Ok(users);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        // Pulling just the two columns we need into memory (not the
        // whole User row) keeps this cheap even as signups grow.
        var signupDates = await _context.Users
            .Select(u => u.CreatedAt)
            .ToListAsync();

        // GroupBy on a raw DateTime.Date often doesn't translate cleanly
        // to SQL in EF Core — grouping in plain C#/LINQ-to-Objects after
        // fetching avoids that entirely, and at coming-soon-page scale
        // this list is small enough that it costs nothing.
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