using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniTube.Identity.Auth;
using MiniTube.Identity.Data;
using MiniTube.ServiceDefaults;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

// Database
builder.Services.AddDbContext<UsersDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("IdentityDb")));
builder.Services.AddHealthChecks().AddDbContextCheck<UsersDbContext>();
builder.Services.AddOpenTelemetry().WithTracing(tracing => tracing.AddNpgsql());

// Users: ASP.NET Core Identity's user store and password hashing, without its cookies or UI.
builder.Services
    .AddIdentityCore<User>(options =>
    {
        // Length matters; character-class rules don't (NIST SP 800-63B).
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        // Lockout keeps Identity's defaults: 5 failed attempts lock the account for 5 minutes.
    })
    .AddEntityFrameworkStores<UsersDbContext>()
    .AddSignInManager();

// Tokens: Identity signs with its private key and checks its own tokens (for /me) with the same key in memory.
var signingKey = new SigningKey(builder.Configuration["Jwt:KeyPath"]
    ?? throw new InvalidOperationException("Jwt:KeyPath is not configured."));
builder.Services.AddSingleton(signingKey);
builder.Services.AddSingleton<TokenService>();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // keep JWT claim names ("sub", "name") instead of long .NET URIs
        options.TokenValidationParameters.ValidIssuer = TokenService.Issuer;
        options.TokenValidationParameters.ValidAudience = TokenService.Audience;
        options.TokenValidationParameters.IssuerSigningKey = signingKey.Key;
    });
builder.Services.AddAuthorization();

builder.Services.AddValidation();

var app = builder.Build();

// ponytail: migrating at startup is fine with one Identity instance; with several, run migrations as a separate job.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<UsersDbContext>().Database.MigrateAsync();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapAuthEndpoints();

app.Run();
