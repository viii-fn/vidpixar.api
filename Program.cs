using VidPixar.Api.Data;              // Imports the namespace where AppDbContext lives (Data/ folder),
                                        // so this file can reference the class by name.
using VidPixar.Api.Services;
using Microsoft.EntityFrameworkCore;   // Imports the namespace containing AddDbContext, used below.
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Registers AppDbContext into the dependency injection (DI) container.
// This is what lets a controller later just ASK for an AppDbContext in its
// constructor and receive a working, already-connected instance automatically —
// you'll never manually write "new AppDbContext(...)" anywhere.

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5173",
                "https://vidpixar.pxxl.click",
                "https://vidpixar.vercel.app"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddHttpClient<GeoLocationService>();
builder.Services.AddDbContext<AppDbContext>(options =>
    // "options =>" is a lambda — a small inline function. It receives a
    // configuration object (options) and sets it up before AddDbContext finishes.
    options.UseNpgsql(
        // UseNpgsql tells EF Core "the database on the other end is Postgres"
        // (as opposed to SQL Server, MySQL, etc.) and wires in the Npgsql driver.
        builder.Configuration.GetConnectionString("DefaultConnection")
        // At runtime, this reads the connection string back out of configuration.
        // builder.Configuration checks multiple sources automatically:
        // appsettings.json, environment variables, and — in Development mode —
        // your user secrets file. Since we only set it via user secrets, that's
        // where the value comes from.
    ));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    // Tells the app: "by default, use JWT bearer tokens as the way
    // requests prove who they are."
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            // Checks the token's signature was actually produced using
            // OUR signing key — this is what prevents someone from
            // forging their own fake token.
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)
            ),
            ValidateIssuer = false,
            ValidateAudience = false,
            // Both set false for now — these add extra checks (which
            // service issued it, which service it's intended for) that
            // matter more once you have multiple services talking to
            // each other. Fine to skip for a single-API project.
        };
    });

builder.Services.AddAuthorization();
// Registers the authorization SYSTEM (the thing that reads [Authorize]
// attributes and decides yes/no). Different from AddAuthentication above:
// authentication = "who are you", authorization = "are you allowed to do this."

builder.Services.AddScoped<TokenService>();
// AddScoped: tells the DI container HOW LONG an instance of TokenService
// should live. "Scoped" means one instance per incoming HTTP request —
// created fresh for each request, then discarded. (Compare to
// AddSingleton = one instance for the whole app's lifetime, or
// AddTransient = a new instance every single time it's asked for.)

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
// Reads the incoming request's JWT (if present) and establishes WHO
// the user is. Must run before UseAuthorization, since you can't check
// permissions for an identity that hasn't been established yet.

// app.UseAuthorization();
// Already in your file from the template — just confirm it comes
// AFTER UseAuthentication now, not before.
app.UseAuthorization();
app.MapControllers();
app.Run();