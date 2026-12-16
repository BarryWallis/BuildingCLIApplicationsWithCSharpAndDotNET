namespace Bookmarkr07;

/// <summary>Describes a bookmark name that changed because an existing URL was re-imported.</summary>
/// <param name="OldName">The name previously associated with the URL.</param>
/// <param name="NewName">The name supplied by the import.</param>
/// <param name="Url">The shared bookmark URL.</param>
internal record BookmarkConflictModel(string OldName, string NewName, string Url);