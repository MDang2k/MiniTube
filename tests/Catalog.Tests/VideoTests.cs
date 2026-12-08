using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Storage.Blobs;
using MiniTube.Catalog.Videos;

namespace MiniTube.Catalog.Tests;

public class VideoTests(CatalogApiFactory factory) : IClassFixture<CatalogApiFactory>
{
    // Talks to storage directly, like the browser does with an Upload URL.
    private static readonly HttpClient Storage = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_returns_an_upload_url_that_accepts_the_original()
    {
        var owner = ClientFor(Guid.NewGuid(), "Alex");

        var created = await CreateVideoAsync(owner, "My first video");
        var upload = await PutOriginalAsync(created.UploadUrl);

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var blob = new BlobServiceClient(factory.BlobConnectionString)
            .GetBlobContainerClient("uploads")
            .GetBlobClient(created.Id.ToString());
        Assert.True(await blob.ExistsAsync(Ct));
    }

    [Fact]
    public async Task Upload_url_cannot_read_the_original()
    {
        var owner = ClientFor(Guid.NewGuid(), "Alex");
        var created = await CreateVideoAsync(owner, "Private original");
        await PutOriginalAsync(created.UploadUrl);

        var read = await Storage.GetAsync(created.UploadUrl, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
    }

    [Fact]
    public async Task Create_without_a_token_returns_401()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/api/videos", new CreateVideoRequest("Nope", null), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Public_list_shows_a_video_only_once_it_is_ready()
    {
        var owner = ClientFor(Guid.NewGuid(), "Alex");
        var created = await CreateVideoAsync(owner, "Soon ready");

        Assert.DoesNotContain(created.Id, await PublicListIdsAsync());

        await factory.SetStatusAsync(created.Id, VideoStatus.Ready);

        Assert.Contains(created.Id, await PublicListIdsAsync());
    }

    [Fact]
    public async Task A_video_that_is_not_ready_is_visible_to_its_owner_only()
    {
        var owner = ClientFor(Guid.NewGuid(), "Alex");
        var stranger = ClientFor(Guid.NewGuid(), "Sam");
        var created = await CreateVideoAsync(owner, "Not ready yet");

        var asOwner = await owner.GetAsync($"/api/videos/{created.Id}", Ct);
        var asStranger = await stranger.GetAsync($"/api/videos/{created.Id}", Ct);
        var anonymous = await factory.CreateClient().GetAsync($"/api/videos/{created.Id}", Ct);

        Assert.Equal(HttpStatusCode.OK, asOwner.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, asStranger.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, anonymous.StatusCode);
    }

    [Fact]
    public async Task My_videos_lists_only_the_callers_videos()
    {
        var alex = ClientFor(Guid.NewGuid(), "Alex");
        var sam = ClientFor(Guid.NewGuid(), "Sam");
        var mine = await CreateVideoAsync(alex, "Alex's video");
        var theirs = await CreateVideoAsync(sam, "Sam's video");

        var page = await alex.GetFromJsonAsync<VideoPage>("/api/me/videos", Ct);

        Assert.NotNull(page);
        var video = Assert.Single(page.Items);
        Assert.Equal(mine.Id, video.Id);
        Assert.Equal("Alex", video.OwnerName);
        Assert.Equal(VideoStatus.PendingUpload, video.Status);
        Assert.DoesNotContain(page.Items, v => v.Id == theirs.Id);
    }

    private HttpClient ClientFor(Guid userId, string displayName)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", factory.CreateToken(userId, displayName));
        return client;
    }

    private static async Task<CreateVideoResponse> CreateVideoAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/api/videos", new CreateVideoRequest(title, "A test video"), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreateVideoResponse>(Ct))!;
    }

    private static Task<HttpResponseMessage> PutOriginalAsync(Uri uploadUrl)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, uploadUrl)
        {
            Content = new ByteArrayContent("not really a video"u8.ToArray()),
        };
        request.Headers.Add("x-ms-blob-type", "BlockBlob"); // required by the Blob API for a single-request upload
        return Storage.SendAsync(request, Ct);
    }

    private async Task<IEnumerable<Guid>> PublicListIdsAsync()
    {
        var page = await factory.CreateClient()
            .GetFromJsonAsync<VideoPage>($"/api/videos?pageSize={VideoEndpoints.MaxPageSize}", Ct);
        return page!.Items.Select(v => v.Id);
    }
}
