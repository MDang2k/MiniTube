using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Extensions.Options;

namespace MiniTube.Catalog.Storage;

public sealed class StorageOptions
{
    /// <summary>
    /// Blob endpoint as the browser sees it (e.g. http://localhost:10000/devstoreaccount1). Catalog itself may
    /// reach storage at another host (http://azurite:10000 inside Compose). Empty = use Catalog's own endpoint.
    /// </summary>
    public string? PublicBlobEndpoint { get; set; }

    /// <summary>Origins allowed to PUT to Upload URLs from the browser.</summary>
    public string[] CorsOrigins { get; set; } = [];
}

public record UploadUrl(Uri Url, DateTimeOffset ExpiresAt);

/// <summary>Catalog's view of Blob storage: creates the containers and hands out Upload URLs.</summary>
public sealed class BlobStorage(BlobServiceClient service, IOptions<StorageOptions> options)
{
    public const string UploadsContainer = "uploads";
    public const string MediaContainer = "media";
    public static readonly TimeSpan UploadUrlLifetime = TimeSpan.FromMinutes(15);

    /// <summary>Creates the containers and the CORS rule if they're missing. Safe to run on every start.</summary>
    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        await service.GetBlobContainerClient(UploadsContainer)
            .CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
        await service.GetBlobContainerClient(MediaContainer)
            .CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: cancellationToken);

        // The browser PUTs the Original straight to storage, from another origin than the app,
        // so storage must allow it (CORS). Read-modify-write: Azurite rejects a request that
        // sends only the CORS part of the service properties (real Azure accepts either).
        BlobServiceProperties properties = await service.GetPropertiesAsync(cancellationToken);
        properties.Cors =
        [
            new BlobCorsRule
            {
                AllowedOrigins = string.Join(',', options.Value.CorsOrigins),
                AllowedMethods = "PUT",
                AllowedHeaders = "*",
                ExposedHeaders = "*",
                MaxAgeInSeconds = 3600,
            },
        ];
        await service.SetPropertiesAsync(properties, cancellationToken);
    }

    /// <summary>
    /// A SAS URL that lets whoever holds it create or overwrite uploads/{videoId}, and nothing else,
    /// for 15 minutes. Signed with the account key, so storage can check it without asking Catalog.
    /// </summary>
    public UploadUrl CreateUploadUrl(Guid videoId)
    {
        var blob = service.GetBlobContainerClient(UploadsContainer).GetBlobClient(videoId.ToString());
        var expiresAt = DateTimeOffset.UtcNow + UploadUrlLifetime;
        // No start time: a start time slightly in the future (clock differences) makes a fresh URL fail.
        var sasUri = blob.GenerateSasUri(BlobSasPermissions.Create | BlobSasPermissions.Write, expiresAt);

        var publicEndpoint = options.Value.PublicBlobEndpoint;
        if (string.IsNullOrEmpty(publicEndpoint))
        {
            return new UploadUrl(sasUri, expiresAt);
        }

        // The signature covers account, container and blob name, not the host, so swapping the host keeps it valid.
        var publicUri = new Uri($"{publicEndpoint.TrimEnd('/')}/{UploadsContainer}/{blob.Name}{sasUri.Query}");
        return new UploadUrl(publicUri, expiresAt);
    }
}
