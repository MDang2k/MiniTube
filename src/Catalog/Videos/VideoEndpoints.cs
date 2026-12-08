using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using MiniTube.Catalog.Data;
using MiniTube.Catalog.Storage;

namespace MiniTube.Catalog.Videos;

public static class VideoEndpoints
{
    public const int MaxPageSize = 50;

    public static IEndpointRouteBuilder MapVideoEndpoints(this IEndpointRouteBuilder app)
    {
        var videos = app.MapGroup("/api/videos");
        videos.MapPost("/", Create).RequireAuthorization();
        videos.MapGet("/", ListReady);
        videos.MapGet("/{id:guid}", GetById);

        app.MapGet("/api/me/videos", ListMine).RequireAuthorization();

        return app;
    }

    private static async Task<Created<CreateVideoResponse>> Create(
        CreateVideoRequest request, ClaimsPrincipal user, CatalogDbContext db, BlobStorage storage,
        CancellationToken cancellationToken)
    {
        // Owner id and name come from the token: Catalog keeps its own copy instead of asking Identity.
        var video = new Video
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim() ?? "",
            OwnerId = UserIdOf(user) ?? throw new InvalidOperationException("Authenticated user without a 'sub' claim."),
            OwnerName = user.FindFirstValue(JwtRegisteredClaimNames.Name) ?? "",
        };
        db.Videos.Add(video);
        await db.SaveChangesAsync(cancellationToken);

        var upload = storage.CreateUploadUrl(video.Id);
        return TypedResults.Created(
            $"/api/videos/{video.Id}",
            new CreateVideoResponse(video.Id, upload.Url, upload.ExpiresAt));
    }

    private static async Task<Ok<VideoPage>> ListReady(
        CatalogDbContext db, CancellationToken cancellationToken,
        [Range(1, int.MaxValue)] int page = 1,
        [Range(1, MaxPageSize)] int pageSize = 20)
    {
        var ready = db.Videos.Where(v => v.Status == VideoStatus.Ready);
        return TypedResults.Ok(await ToPageAsync(ready, page, pageSize, cancellationToken));
    }

    private static async Task<Ok<VideoPage>> ListMine(
        ClaimsPrincipal user, CatalogDbContext db, CancellationToken cancellationToken,
        [Range(1, int.MaxValue)] int page = 1,
        [Range(1, MaxPageSize)] int pageSize = 20)
    {
        var userId = UserIdOf(user);
        var mine = db.Videos.Where(v => v.OwnerId == userId);
        return TypedResults.Ok(await ToPageAsync(mine, page, pageSize, cancellationToken));
    }

    private static async Task<Results<Ok<VideoResponse>, NotFound>> GetById(
        Guid id, ClaimsPrincipal user, CatalogDbContext db, CancellationToken cancellationToken)
    {
        var video = await db.Videos.FindAsync([id], cancellationToken);

        // Only Ready Videos are public. Anything else is visible to its Owner only; everyone else gets the
        // same 404 as for an id that doesn't exist, so they can't even tell it's there.
        if (video is null || (video.Status != VideoStatus.Ready && video.OwnerId != UserIdOf(user)))
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(VideoResponse.From(video));
    }

    private static async Task<VideoPage> ToPageAsync(
        IQueryable<Video> query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var videos = await query
            .OrderByDescending(v => v.CreatedAt)
            .ThenByDescending(v => v.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new VideoPage(videos.Select(VideoResponse.From).ToList(), page, pageSize, totalCount);
    }

    /// <summary>The caller's user id from the token's "sub" claim, or null when anonymous.</summary>
    private static Guid? UserIdOf(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;
}
