namespace Bookmarkr.Services.BookmarkService;

public interface IBookmarkService
{
    void AddLink(string name, string url, string category, bool showSuccessMessage = true);
    Bookmark? GetBookmarkByName(string name);
    IList<Bookmark> GetBookmarks();
    IList<Bookmark> GetBookmarksByCategory(string category);
    IList<string> GetCategories();
    BookmarkConflictModel? Import(Bookmark bookmark);
    void Import(List<Bookmark> bookmarks, bool isMerging);
    void ListLinks();
    void RemoveLink(string name, bool showSuccessMessage = true);
    void UpdateLink(string name, string url, string? category);
}