using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using MiniTube.Catalog.Data;
using MiniTube.Catalog.Storage;
using MiniTube.Catalog.Videos;
using MiniTube.ServiceDefaults;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

// Database
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("CatalogDb")));
builder.Services.AddOpenTelemetry().WithTracing(tracing => tracing.AddNpgsql());

// Blob storage
builder.Services.AddSingleton(new BlobServiceClient(builder.Configuration.GetConnectionString("Blobs")));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection("Storage"));
builder.Services.AddSingleton<BlobStorage>();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<CatalogDbContext>()
    .AddCheck<BlobStorageHealthCheck>("blob-storage");

// Tokens: issued by Identity. With Authority set, JwtBearer downloads Identity's discovery document and
// public keys (JWKS) once, caches them, and from then on checks every token locally.
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Jwt:Authority"];
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment(); // Identity is plain HTTP in dev
        options.MapInboundClaims = false; // keep "sub" and "name" as they are in the token
        options.TokenValidationParameters.ValidIssuer = "minitube-identity";
        options.TokenValidationParameters.ValidAudience = "minitube";
    });
builder.Services.AddAuthorization();

builder.Services.AddValidation();

var app = builder.Build();

// ponytail: migrating and creating containers at startup is fine with one Catalog instance;
// with several, move both into a separate setup job.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.MigrateAsync();
}
await app.Services.GetRequiredService<BlobStorage>().EnsureCreatedAsync();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints();
app.MapVideoEndpoints();

app.Run();
