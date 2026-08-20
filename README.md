# Official backend for Vid Pixar
### Built on C# webapi
---

```bash
 dotnet add package BCrypt.Net-Next
 dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
```

### BCrypt.Net-Next: a password hashing library. Never store plain-text
### passwords — BCrypt turns "mypassword123" into a scrambled, salted,
### one-way string that can be VERIFIED against but never reversed back
### into the original password, even if your database ever leaks.

### Microsoft.AspNetCore.Authentication.JwtBearer: lets ASP.NET Core
### understand and validate JWTs (JSON Web Tokens) — the "proof of login"
### your frontend will attach to every request after a user signs in.

```bash
dotnet user-secrets set "Jwt:Key" "a-random-string-at-least-32-characters-long-change-this"
```
// This is the secret key used to CREATE and VERIFY tokens. Anyone who
// has this key could forge a valid login token for any user, which is
// why it lives in user-secrets, not appsettings.json — same reasoning
// as the DB password.