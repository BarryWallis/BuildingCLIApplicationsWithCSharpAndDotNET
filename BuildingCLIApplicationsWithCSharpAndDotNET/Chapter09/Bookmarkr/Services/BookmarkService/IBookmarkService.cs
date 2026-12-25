namespace Bookmarkr.Services.BookmarkService;

/// <summary>Defines operations for managing, importing, exporting, and updating bookmarks.</summary>
public interface IBookmarkService
{
    /// <summary>Adds a bookmark and optionally displays a success message.</summary>
    void AddLink(string name, string url, string category, bool showSuccessMessage = true);

    /// <summary>Exports all bookmarks to a file.</summary>
    void ExportBookmarks();

    /// <summary>Finds a bookmark by name.</summary>
    Bookmark? GetBookmarkByName(string name);

    /// <summary>Gets all current bookmarks.</summary>
    IList<Bookmark> GetBookmarks();

    /// <summary>Gets bookmarks assigned to a category.</summary>
    IList<Bookmark> GetBookmarksByCategory(string category);

    /// <summary>Gets the distinct bookmark categories.</summary>
    IList<string> GetCategories();

    /// <summary>Imports one bookmark and reports any name conflict.</summary>
    BookmarkConflictModel? Import(Bookmark bookmark);

    /// <summary>Imports a collection of bookmarks with optional merging.</summary>
    void Import(IList<Bookmark> bookmarks, bool isMerging = false);

    /// <summary>Lists all current bookmarks.</summary>
    void ListLinks();

    /// <summary>Removes a bookmark and optionally displays a success message.</summary>
    void RemoveLink(string name, bool showSuccessMessage = true);

    /// <summary>Updates an existing bookmark.</summary>
    void UpdateLink(string name, string url, string? category);

    /// <summary>Displays bookmarks in a visual tree.</summary>
    void ViewBookmarks();

    /// <summary>Clears all bookmarks.</summary>
    void ClearAllBookmarks();
}