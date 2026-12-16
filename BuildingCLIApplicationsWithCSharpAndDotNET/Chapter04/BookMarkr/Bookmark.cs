namespace Bookmarkr04;

/// <summary>Represents a named link held by the bookmark service.</summary>
internal class Bookmark
{
    /// <summary>Gets the name used to identify the bookmark.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the bookmark's destination URL.</summary>
    public required string Url { get; init; }
}
