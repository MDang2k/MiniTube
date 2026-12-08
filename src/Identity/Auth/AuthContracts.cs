using System.ComponentModel.DataAnnotations;
using MiniTube.Identity.Data;

namespace MiniTube.Identity.Auth;

// Request and response bodies of /api/auth. The attributes are checked automatically before the
// handler runs (builder.Services.AddValidation()); a bad body gets a 400 ValidationProblem.

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password,
    [Required, StringLength(User.DisplayNameMaxLength)] string DisplayName);

public record LoginRequest(
    [Required] string Email,
    [Required] string Password);

public record LoginResponse(string AccessToken, DateTime ExpiresAt);

public record MeResponse(Guid Id, string Email, string DisplayName);
