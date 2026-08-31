namespace VidPixar.Api.DTOs;
// DTO = "Data Transfer Object." These are separate from your User model
// on purpose — the User model has fields like PasswordHash that should
// NEVER be sent to or received from a client directly. DTOs are the
// controlled "shape" of what actually crosses the network.

public class RegisterDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;  // plain text, ONLY at this stage —
    // it gets hashed immediately in the controller
    // and never stored or logged as-is.
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = "Client";
}

public class LoginDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;   // the JWT the frontend will store and send back
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class ChangePasswordDto
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}
