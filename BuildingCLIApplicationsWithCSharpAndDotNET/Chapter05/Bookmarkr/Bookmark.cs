namespace Bookmarkr05;

/// <summary>Represents a named link held by the bookmark service.</summary>
/// <param name="Name">The bookmark's display name.</param>
/// <param name="Url">The bookmark's destination URL.</param>
/// <param name="Category">The bookmark's category.</param>
internal record Bookmark(string Name, string Url, string Category);
