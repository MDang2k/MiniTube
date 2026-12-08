using System.Text.Json.Serialization;

namespace MiniTube.Catalog.Videos;

/// <summary>Where a Video is in its life (see GLOSSARY.md). Serialized and stored as text.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<VideoStatus>))]
public enum VideoStatus
{
    /// <summary>Created; waiting for the Owner to send the Original to the Upload URL.</summary>
    PendingUpload,

    /// <summary>Original received; waiting to be transcoded.</summary>
    Queued,

    /// <summary>Renditions and Thumbnail exist; visible to everyone.</summary>
    Ready,

    /// <summary>Could not be transcoded; Error says why.</summary>
    Failed,
}
