using Bookmarkr09;

namespace Bookmarkr09.Services.BookmarkService;

/// <summary>Defines operations for managing, importing, exporting, and updating bookmarks.</summary>
public interface IBookmarkService
{
    /// <summary>Adds a bookmark and optionally displays a success message.</summary>
    /// <param name="name">The bookmark name.</param>
    /// <param name="url">The bookmark destination URL.</param>
    /// <param name="category">The bookmark category.</param>
    /// <param name="showSuccessMessage">Whether to display the success message.</param>
    void AddLink(string name, string url, string category, bool showSuccessMessage = true);

    /// <summary>Exports all bookmarks to a file.</summary>
    void ExportBookmarks();

    /// <summary>Finds a bookmark by name.</summary>
    /// <param name="name">The bookmark name to find.</param>
    /// <returns>The matching bookmark, or <see langword="null"/> when no match exists.</returns>
    Bookmark? GetBookmarkByName(string name);

    /// <summary>Gets all current bookmarks.</summary>
    /// <returns>The current bookmarks in insertion order.</returns>
    IList<Bookmark> GetBookmarks();

    /// <summary>Gets bookmarks assigned to a category.</summary>
    /// <param name="category">The category name to match.</param>
    /// <returns>The bookmarks assigned to the requested category.</returns>
    IList<Bookmark> GetBookmarksByCategory(string category);

    /// <summary>Gets the distinct bookmark categories.</summary>
    /// <returns>The distinct category names.</returns>
    IList<string> GetCategories();

    /// <summary>Imports one bookmark and reports any name conflict.</summary>
    /// <param name="bookmark">The bookmark to import.</param>
    /// <returns>Conflict details, or <see langword="null"/> when no conflict occurs.</returns>
    BookmarkConflictModel? Import(Bookmark bookmark);

    /// <summary>Imports a collection of bookmarks with optional merging.</summary>
    /// <param name="bookmarks">The bookmarks to import.</param>
    /// <param name="isMerging">Whether to merge with existing bookmarks instead of replacing them.</param>
    void Import(IList<Bookmark> bookmarks, bool isMerging = false);

    /// <summary>Lists all current bookmarks.</summary>
    void ListLinks();

    /// <summary>Removes a bookmark and optionally displays a success message.</summary>
    /// <param name="name">The name of the bookmark to remove.</param>
    /// <param name="showSuccessMessage">Whether to display the success message.</param>
    void RemoveLink(string name, bool showSuccessMessage = true);

    /// <summary>Updates an existing bookmark.</summary>
    /// <param name="name">The name of the bookmark to update.</param>
    /// <param name="url">The replacement destination URL.</param>
    /// <param name="category">The replacement category, or <see langword="null"/> to preserve the existing category.</param>
    void UpdateLink(string name, string url, string? category);

    /// <summary>Displays bookmarks in a visual tree.</summary>
    void ViewBookmarks();

    /// <summary>Clears all bookmarks.</summary>
    void ClearAllBookmarks();
}