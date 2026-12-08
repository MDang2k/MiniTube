using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace MiniTube.Identity.Tests;

/// <summary>
/// Runs the real Identity service in memory against a real Postgres in Docker (Testcontainers).
/// One instance is shared by every test in a class, so tests use unique emails instead of a clean database.
/// </summary>
public sealed class IdentityApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly string keyPath = Path.Combine(Path.GetTempPath(), $"minitube-test-key-{Guid.NewGuid()}.pem");

    public async ValueTask InitializeAsync() => await postgres.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting values are visible while Program.cs is still configuring services.
        builder.UseSetting("ConnectionStrings:IdentityDb", postgres.GetConnectionString());
        builder.UseSetting("Jwt:KeyPath", keyPath);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await postgres.DisposeAsync();
        File.Delete(keyPath);
    }
}
