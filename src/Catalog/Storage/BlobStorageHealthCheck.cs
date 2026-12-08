using Azure.Storage.Blobs;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MiniTube.Catalog.Storage;

/// <summary>Healthy when Blob storage answers a cheap request.</summary>
public sealed class BlobStorageHealthCheck(BlobServiceClient service) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await service.GetBlobContainerClient(BlobStorage.UploadsContainer).ExistsAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Blob storage is unreachable.", exception);
        }
    }
}
