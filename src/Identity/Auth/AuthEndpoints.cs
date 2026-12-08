using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using MiniTube.Identity.Data;

namespace MiniTube.Identity.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");
        auth.MapPost("/register", Register);
        auth.MapPost("/login", Login);
        auth.MapGet("/me", Me).RequireAuthorization();

        // Discovery documents, so other services can use the standard AddJwtBearer(Authority = ...).
        // Internal only: the gateway does not route /.well-known.
        app.MapGet("/.well-known/openid-configuration", (HttpRequest request) => new
        {
            issuer = TokenService.Issuer,
            jwks_uri = $"{request.Scheme}://{request.Host}/.well-known/jwks.json",
        });
        app.MapGet("/.well-known/jwks.json", (SigningKey key) => new { keys = new[] { key.PublicJwk } });

        return app;
    }

    private static async Task<Results<Created, Conflict, ValidationProblem>> Register(
        RegisterRequest request, UserManager<User> users)
    {
        var user = new User
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName.Trim(),
        };

        var result = await users.CreateAsync(user, request.Password);
        if (result.Succeeded)
        {
            return TypedResults.Created();
        }

        // UserName is the email too, so a taken email shows up as either error code.
        if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return TypedResults.Conflict();
        }

        return TypedResults.ValidationProblem(result.Errors
            .GroupBy(e => e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));
    }

    private static async Task<Results<Ok<LoginResponse>, UnauthorizedHttpResult>> Login(
        LoginRequest request, UserManager<User> users, SignInManager<User> signIn, TokenService tokens)
    {
        // Unknown email, wrong password and locked-out account all get the same 401,
        // so a caller can't tell which one happened.
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return TypedResults.Unauthorized();
        }

        // Checks the password and counts failures: 5 in a row lock the account for 5 minutes.
        var check = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!check.Succeeded)
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(tokens.CreateToken(user));
    }

    private static async Task<Results<Ok<MeResponse>, UnauthorizedHttpResult>> Me(
        ClaimsPrincipal principal, UserManager<User> users)
    {
        var userId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var user = userId is null ? null : await users.FindByIdAsync(userId);
        if (user is null)
        {
            // Valid token, but the user no longer exists.
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(new MeResponse(user.Id, user.Email!, user.DisplayName));
    }
}
