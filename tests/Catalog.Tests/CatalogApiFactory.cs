using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MiniTube.Catalog.Data;
using MiniTube.Catalog.Videos;
using Testcontainers.Azurite;
using Testcontainers.PostgreSql;

namespace MiniTube.Catalog.Tests;

/// <summary>
/// Runs the real Catalog service in memory against a real Postgres and a real Azurite in Docker.
/// Identity isn't running, so the factory plays its part: it signs tokens with its own test key and
/// tells Catalog to trust that key instead of downloading Identity's.
/// </summary>
public sealed class CatalogApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    private readonly AzuriteContainer azurite = new AzuriteBuilder("mcr.microsoft.com/azure-storage/azurite")
        .WithCommand("--skipApiVersionCheck")
        .Build();

    private readonly RsaSecurityKey signingKey = new(RSA.Create(2048));

    public string BlobConnectionString => azurite.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(postgres.StartAsync(), azurite.StartAsync());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:CatalogDb", postgres.GetConnectionString());
        builder.UseSetting("ConnectionStrings:Blobs", azurite.GetConnectionString());
        // Upload URLs point straight at the test container (no host swap).
        builder.UseSetting("Storage:PublicBlobEndpoint", "");

        builder.ConfigureTestServices(services =>
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                // No Authority: nothing to download; trust the test key directly.
                options.Authority = null;
                options.TokenValidationParameters.IssuerSigningKey = signingKey;
            }));
    }

    /// <summary>A token like the ones Identity issues, for a user of our choosing.</summary>
    public string CreateToken(Guid userId, string displayName) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "minitube-identity",
            Audience = "minitube",
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256),
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = userId.ToString(),
                [JwtRegisteredClaimNames.Name] = displayName,
            },
        });

    /// <summary>Sets a Video's status directly in the database (no endpoint does this before Phase 5).</summary>
    public async Task SetStatusAsync(Guid videoId, VideoStatus status)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await db.Videos.Where(v => v.Id == videoId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.Status, status));
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Task.WhenAll(postgres.DisposeAsync().AsTask(), azurite.DisposeAsync().AsTask());
    }
}
