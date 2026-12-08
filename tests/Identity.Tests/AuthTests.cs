using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MiniTube.Identity.Auth;

namespace MiniTube.Identity.Tests;

public class AuthTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    private const string Password = "correct horse battery";

    private readonly HttpClient client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_then_login_then_me_returns_the_new_user()
    {
        var email = NewEmail();

        var register = await RegisterAsync(email, "Alex");
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var token = await LoginAsync(email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var me = await client.GetFromJsonAsync<MeResponse>("/api/auth/me", Ct);

        Assert.NotNull(me);
        Assert.Equal(email, me.Email);
        Assert.Equal("Alex", me.DisplayName);
    }

    [Fact]
    public async Task Register_with_a_taken_email_returns_409()
    {
        var email = NewEmail();
        await RegisterAsync(email, "First");

        var second = await RegisterAsync(email.ToUpperInvariant(), "Second");

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_returns_401()
    {
        var email = NewEmail();
        await RegisterAsync(email, "Alex");

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "wrong password"), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Me_without_a_token_returns_401()
    {
        var me = await client.GetAsync("/api/auth/me", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Token_validates_with_only_the_published_jwks()
    {
        // What Catalog will do: trust nothing but the public keys from /.well-known/jwks.json.
        var email = NewEmail();
        await RegisterAsync(email, "Alex");
        var token = await LoginAsync(email, Password);

        var jwks = new JsonWebKeySet(await client.GetStringAsync("/.well-known/jwks.json", Ct));
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "minitube-identity",
            ValidAudience = "minitube",
            IssuerSigningKeys = jwks.GetSigningKeys(),
        });

        Assert.True(result.IsValid, result.Exception?.Message);
        Assert.Equal("Alex", result.Claims["name"]);
    }

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    private Task<HttpResponseMessage> RegisterAsync(string email, string displayName) =>
        client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, Password, displayName), Ct);

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>(Ct);
        return body!.AccessToken;
    }
}
