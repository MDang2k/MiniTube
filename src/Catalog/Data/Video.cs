using MiniTube.Catalog.Videos;

namespace MiniTube.Catalog.Data;

/// <summary>Something an Owner shares (see GLOSSARY.md). Catalog's own copy of everything it needs.</summary>
public class Video
{
    public const int TitleMaxLength = 100;
    public const int DescriptionMaxLength = 5000;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Title { get; set; }

    public string Description { get; set; } = "";

    /// <summary>The Owner's user id, copied from the token's "sub" claim. Never joined to Identity's database.</summary>
    public required Guid OwnerId { get; init; }

    /// <summary>The Owner's display name, copied from the token's "name" claim when the Video was created.</summary>
    public required string OwnerName { get; init; }

    public VideoStatus Status { get; set; } = VideoStatus.PendingUpload;

    /// <summary>Why transcoding failed; set only when Status is Failed.</summary>
    public string? Error { get; set; }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
