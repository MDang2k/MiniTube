// Lists every container and blob in the local Azurite (development only).
// Usage, with Azurite running:  dotnet run scripts/list-blobs.cs
// A .NET 10 file-based app: no project file; the lines starting with #: configure it.
#:package Azure.Storage.Blobs
#:property PublishAot=false

using Azure.Storage.Blobs;

// "UseDevelopmentStorage=true" = Azurite at 127.0.0.1:10000 with its well-known dev account.
var service = new BlobServiceClient("UseDevelopmentStorage=true");

await foreach (var container in service.GetBlobContainersAsync())
{
    Console.WriteLine($"{container.Name}/");
    await foreach (var blob in service.GetBlobContainerClient(container.Name).GetBlobsAsync())
    {
        Console.WriteLine($"  {blob.Name}  {blob.Properties.ContentLength} bytes  {blob.Properties.LastModified:u}");
    }
}
