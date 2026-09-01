using Microsoft.AspNetCore.Mvc;              // Base classes for controllers: ControllerBase, ActionResult, attributes like [HttpPost].
using Microsoft.EntityFrameworkCore;          // Needed for async EF Core methods like AnyAsync().
using VidPixar.Api.Data;
using VidPixar.Api.DTOs;
using VidPixar.Api.Models;
using VidPixar.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace VidPixar.Api.Controllers;

[ApiController]
// [ApiController] switches on a bundle of conventions for you automatically:
// - request bodies get validated against DTO rules before your method even runs
// - invalid input auto-returns 400 Bad Request with no code from you
// - route parameters and JSON bodies get bound to method parameters automatically

[Route("api/[controller]")]
// [controller] is a placeholder — ASP.NET Core replaces it with the class name
// minus "Controller", so "AuthController" becomes the route "api/auth".

public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly TokenService _tokenService;
    private readonly GeoLocationService _geoService;
    // "private readonly" fields: set once (in the constructor) and never
    // reassigned afterward. This is the standard pattern for anything
    // handed to you via dependency injection.

    public AuthController(AppDbContext context, TokenService tokenService, GeoLocationService geoService)
    {
        // Nothing manual happens here — the DI container automatically
        // supplies both of these because we registered them in Program.cs
        // (AddDbContext and AddScoped<TokenService> respectively).
        _context = context;
        _tokenService = tokenService;
        _geoService = geoService;
    }

    [HttpPost("register")]
    // Combined with [Route("api/[controller]")] above, this endpoint's
    // full URL becomes: POST /api/auth/register

    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    // "async Task<T>" — this method runs asynchronously: while it's waiting
    // on the database, the server thread is freed up to handle OTHER
    // requests instead of sitting idle. Essential for a web server under
    // real traffic. ActionResult<T> lets us return either the actual data
    // (200 OK) or an error status (like 400) from the same method.
    {
        // Check if this email is already taken BEFORE trying to create anything.
        bool emailExists = await _context.Users.AnyAsync(u => u.Email == dto.Email);
        // AnyAsync runs a lightweight "does at least one row match?" query —
        // faster than fetching the whole matching row when you only need
        // a yes/no answer. The "await" pauses this method (without blocking
        // the thread) until the database responds.

        if (emailExists)
        {
            return BadRequest("Email is already registered.");
            // BadRequest() is a helper on ControllerBase — returns HTTP 400
            // with the given message as the response body.
        }

        var user = new User
        {
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            // This is the ONE place a plain-text password should ever be
            // read. HashPassword salts and hashes it — dto.Password itself
            // is never stored or logged anywhere.
            DisplayName = dto.DisplayName,
            Role = dto.Role
        };

        _context.Users.Add(user);
        // Add() stages the new user in EF Core's "change tracker" — it does
        // NOT hit the database yet. Nothing is saved until SaveChangesAsync.

        // HttpContext.Connection.RemoteIpAddress is the actual caller's IP as
        // seen by the server. Behind Railway's proxy this can sometimes show
        // the proxy's IP instead of the real visitor — if country data looks
        // wrong for everyone, check the X-Forwarded-For header instead.
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";
        user.Country = await _geoService.GetCountryAsync(ipAddress);

        await _context.SaveChangesAsync();
        // THIS is the line that actually sends an INSERT statement to
        // Supabase and commits it.

        var token = _tokenService.CreateToken(user);
        // Generates a JWT for the user we JUST created, so they're
        // immediately logged in after registering — no separate login
        // step required.

        return Ok(new AuthResponseDto
        {
            Token = token,
            Email = user.Email,
            DisplayName = user.DisplayName,
            Role = user.Role
        });
        // Ok() returns HTTP 200 with this object serialized to JSON —
        // this is exactly what the React frontend will receive back.
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        // FirstOrDefaultAsync: returns the matching User, or null if none
        // exists. Unlike AnyAsync, we actually need the full row here —
        // we need PasswordHash to verify against.

        if (user == null)
        {
            return Unauthorized("Invalid email or password.");
            // Deliberately vague on purpose: never reveal WHICH part was
            // wrong ("email not found" vs "wrong password"). Being specific
            // here would let an attacker enumerate which emails are
            // registered on your platform — a real, common security leak.
        }

        bool passwordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
        // Verify re-hashes the submitted password using the same salt
        // stored inside user.PasswordHash, then compares the results.
        // This is why you can check a password without ever being able
        // to reverse the hash back into the original.

        if (!passwordValid)
        {
            return Unauthorized("Invalid email or password.");
            // Same deliberately-vague message as above — consistency here
            // matters, not just this one line.
        }

        var token = _tokenService.CreateToken(user);

        return Ok(new AuthResponseDto
        {
            Token = token,
            Email = user.Email,
            DisplayName = user.DisplayName,
            Role = user.Role
        });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        var userIdClaim = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
                           ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim == null) return Unauthorized();

        var user = await _context.Users.FindAsync(Guid.Parse(userIdClaim.Value));
        if (user == null) return NotFound();

        // Must prove they know the CURRENT password before setting a new one —
        // otherwise anyone who steals a still-valid token (which lasts 7 days)
        // could lock the real owner out permanently.
        bool currentValid = BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash);
        if (!currentValid) return BadRequest(new { message = "Current password is incorrect." });

        if (dto.NewPassword.Length < 6)
            return BadRequest(new { message = "New password must be at least 6 characters." });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Password updated." });
    }
}
