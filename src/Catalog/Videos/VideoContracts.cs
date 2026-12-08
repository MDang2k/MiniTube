using System.ComponentModel.DataAnnotations;
using MiniTube.Catalog.Data;

namespace MiniTube.Catalog.Videos;

// Request and response bodies of /api/videos and /api/me/videos (see docs/ARCHITECTURE.md).
// The attributes are checked automatically before the handler runs (builder.Services.AddValidation()).

public record CreateVideoRequest(
    [Required, StringLength(Video.TitleMaxLength)] string Title,
    [StringLength(Video.DescriptionMaxLength)] string? Description);

public record CreateVideoResponse(Guid Id, Uri UploadUrl, DateTimeOffset UploadUrlExpiresAt);

public record VideoResponse(
    Guid Id,
    string Title,
    string Description,
    Guid OwnerId,
    string OwnerName,
    VideoStatus Status,
    string? Error,
    DateTimeOffset CreatedAt,
    string? VideoUrl,
    string? ThumbnailUrl)
{
    public static VideoResponse From(Video video)
    {
        // Renditions only exist once the Video is Ready; until then there is nothing to link to.
        var ready = video.Status == VideoStatus.Ready;
        return new VideoResponse(
            video.Id,
            video.Title,
            video.Description,
            video.OwnerId,
            video.OwnerName,
            video.Status,
            video.Error,
            video.CreatedAt,
            ready ? $"/media/{video.Id}/480p.mp4" : null,
            ready ? $"/media/{video.Id}/thumb.jpg" : null);
    }
}

public record VideoPage(IReadOnlyList<VideoResponse> Items, int Page, int PageSize, int TotalCount);
