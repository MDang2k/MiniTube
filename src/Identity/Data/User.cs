using Microsoft.AspNetCore.Identity;

namespace MiniTube.Identity.Data;

/// <summary>A person with an account who can sign in (see GLOSSARY.md).</summary>
public class User : IdentityUser<Guid>
{
    public const int DisplayNameMaxLength = 50;

    public User()
    {
        // Version 7 GUIDs start with a timestamp, so new rows land at the end of the primary-key index
        // instead of at random places in it.
        Id = Guid.CreateVersion7();
    }

    /// <summary>Public name shown next to the User's videos. Not unique.</summary>
    public required string DisplayName { get; set; }
}
