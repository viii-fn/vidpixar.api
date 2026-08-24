using System.IdentityModel.Tokens.Jwt;   // The actual JWT creation library.
using System.Security.Claims;             // "Claims" = pieces of info baked into the token
                                            // (like "this token belongs to user X, role Y").
using System.Text;
using Microsoft.IdentityModel.Tokens;
using VidPixar.Api.Models;

namespace VidPixar.Api.Services;

public class TokenService
{
    private readonly IConfiguration _config;
    // IConfiguration is how you read appsettings.json / user-secrets from
    // inside a service class — it's handed to us automatically by
    // dependency injection, same mechanism that gives controllers their
    // AppDbContext.

    public TokenService(IConfiguration config)
    {
        _config = config;
    }

    public string CreateToken(User user)
    {
        // Claims: statements ABOUT the user, embedded directly inside the
        // token itself. Once issued, anyone holding the token can read
        // these claims without needing to ask the database again.
        
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),   // "sub" = subject = who this token is about
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("role", user.Role)                                    // no standard registered name for role — a plain custom claim is fine
        };

        // Turns the plain-text signing key (from user-secrets) into the
        // byte format the signing algorithm needs.
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!)
        );

        // Credentials = "sign this token with this key, using this algorithm."
        // HmacSha256 is a standard, secure choice for this use case.
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Assembles the actual token: who it's for, what it claims, how
        // it's signed, and when it expires.
        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),   // token is valid for 7 days from now
            signingCredentials: creds
        );

        // Converts the token object into the actual string format
        // (three base64 sections separated by dots) that gets sent
        // to the client and later attached to their requests.
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
