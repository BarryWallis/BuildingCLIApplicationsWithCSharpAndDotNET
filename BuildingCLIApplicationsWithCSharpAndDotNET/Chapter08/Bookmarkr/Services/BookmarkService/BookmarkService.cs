namespace Bookmarkr.Services.BookmarkService;

/// <summary>Manages bookmarks in memory and provides explicit file read and write operations.</summary>
public class BookmarkService : IBookmarkService
{
    private const string BookmarkFileName = "bookmarkr.dat";
    private List<Bookmark> _bookmarks =
    [
        new Bookmark ( "Packt Publishing", "https://packtpub.com/", "Tech Books" ),
        new Bookmark ( "Audi cars", "https://audi.ca", "Cars" ),
        new Bookmark ( "O'Reilly Media", "https://www.oreilly.com/", "Tech Books" ),
        new Bookmark ( "Tesla", "https://www.tesla.com/", "Cars" ),
        new Bookmark ( "Allrecipes", "https://www.allrecipes.com/", "Cooking" ),
        new Bookmark ( "Twitter", "https://twitter.com/", "Social Media" ),
        new Bookmark ( "Manning Publications", "https://www.manning.com/", "Tech Books" ),
        new Bookmark ( "BMW", "https://www.bmw.com/", "Cars" ),
        new Bookmark ( "Food Network", "https://www.foodnetwork.com/", "Cooking" ),
        new Bookmark ( "Facebook", "https://www.facebook.com/", "Social Media" ),
        new Bookmark ( "APress", "https://apress.com/", "Tech Books" ),
        new Bookmark ( "LinkedIn", "https://www.linkedin.com/", "Social Media" ),
        new Bookmark ( "Mercedes-Benz", "https://www.mercedes-benz.com/", "Cars" )
    ];

    /// <summary>Adds a link with a nonblank, case-insensitively unique name and a nonblank URL.</summary>
    /// <param name="name">The name used to identify the bookmark.</param>
    /// <param name="url">The destination URL; it is checked for blankness but not URL validity.</param>
    /// <param name="category">The category assigned to the bookmark.</param>
    /// <param name="showSuccessMessage">Whether to display the success message after the link is added.</param>
    public void AddLink(string name, string url, string category, bool showSuccessMessage = true)
    {
        // Names are unique regardless of case; a duplicate leaves the existing link unchanged.
        if (_bookmarks.Any(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            Helper.ShowWarningMessage([$"A link with the name '{name}' already exists. It will not be added",
                                       $"To update the existing link, use the command: bookmarkr link update --name {name} --url {url}"]);
            return;
        }

        _bookmarks.Add(new Bookmark(name, url, category));

        if (showSuccessMessage)
        {
            Helper.ShowSuccessMessage(["Bookmark successfully added!"]);
            Console.WriteLine(_bookmarks.Count);
        }
    }

    /// <summary>Removes a link with a case-insensitively matching name.</summary>
    /// <param name="name">The name of the bookmark to remove.</param>
    /// <param name="showSuccessMessage">Whether to display the success or warning message for the operation.</param>
    public void RemoveLink(string name, bool showSuccessMessage = true)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            Helper.ShowErrorMessage(["The 'name' for the link is not provided.",
                                     "To remove the existing link, use the command: bookmarkr link remove --name <name>"]);
            return;
        }

        Bookmark? bookmarkToRemove = _bookmarks.FirstOrDefault(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (bookmarkToRemove is null)
        {
            Helper.ShowWarningMessage([$"No link with the name '{name}' exists. No link was removed."]);
            return;
        }

        _ = _bookmarks.Remove(bookmarkToRemove);

        if (showSuccessMessage)
        {
            Helper.ShowSuccessMessage(["Bookmark successfully removed!"]);
        }
    }

    /// <summary>Updates an existing link, matched by name regardless of case.</summary>
    /// <param name="name">The name of the bookmark to update.</param>
    /// <param name="url">The replacement destination URL; it is checked for blankness but not URL validity.</param>
    /// <param name="category">The replacement category, or null to keep the current category.</param>
    public void UpdateLink(string name, string url, string? category)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            Helper.ShowErrorMessage(["The 'name' for the link is not provided.",
                                     "To update the existing link, use the command: bookmarkr link update --name <name> --url <url>"]);
            return;
        }

        if (string.IsNullOrWhiteSpace(url))
        {
            Helper.ShowErrorMessage(["The 'url' for the link is not provided.",
                                     "To update the existing link, use the command: bookmarkr link update --name <name> --url <url>"]);
            return;
        }

        Bookmark? existingBookmark = _bookmarks.FirstOrDefault(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (existingBookmark is null)
        {
            Helper.ShowErrorMessage(["The 'name' to be updated cannot be found.",
                                     "You must use the 'add' command."]);
            return;
        }

        string updatedCategory = category ?? existingBookmark.Category;
        RemoveLink(name, false);
        AddLink(name, url, updatedCategory, false);
        Helper.ShowSuccessMessage(["Bookmark successfully updated!"]);

    }

    /// <summary>Displays all bookmarks in insertion order, or a warning when none exist.</summary>
    public void ListLinks()
    {
        if (_bookmarks.Count == 0)
        {
            Helper.ShowWarningMessage(["No bookmarks have been added yet."]);
            return;
        }

        foreach (Bookmark bookmark in _bookmarks)
        {
            Console.WriteLine($"Name: {bookmark.Name} | URL: {bookmark.Url} | Category: {bookmark.Category}");
        }
    }

    /// <summary>Returns the current in-memory bookmark collection.</summary>
    /// <returns>The bookmarks in insertion order.</returns>
    public IList<Bookmark> GetBookmarks() => _bookmarks;

    /// <summary>Imports a bookmark and replaces an existing bookmark that uses the same URL under another name.</summary>
    /// <param name="bookmark">The bookmark to import.</param>
    /// <returns>Details of the replaced bookmark, or <see langword="null"/> when no name conflict exists.</returns>
    public BookmarkConflictModel? Import(Bookmark bookmark)
    {
        Bookmark? conflict = _bookmarks.FirstOrDefault(b => b.Url == bookmark.Url && b.Name != bookmark.Name);
        if (conflict is not null)
        {
            BookmarkConflictModel conflictModel = new(conflict.Name, bookmark.Name, bookmark.Url);
            _ = _bookmarks.Remove(conflict);
            _bookmarks.Add(bookmark);
            return conflictModel;
        }
        else
        {
            _bookmarks.Add(bookmark);
            return null;
        }
    }

    /// <summary>Imports valid bookmarks, replacing the current collection unless merging is requested.</summary>
    /// <param name="bookmarks">The bookmarks to import.</param>
    /// <param name="isMerging">Whether imported bookmarks should be merged with existing bookmarks.</param>
    public void Import(List<Bookmark> bookmarks, bool isMerging)
    {
        _bookmarks = isMerging ? _bookmarks : [];
        int count = 0;
        foreach (Bookmark bookmark in bookmarks)
        {
            if (string.IsNullOrWhiteSpace(bookmark.Name) || string.IsNullOrWhiteSpace(bookmark.Url) || !IsValidWebUrl(bookmark.Url))
            {
                Helper.ShowWarningMessage([$"The bookmark with name '{bookmark.Name}' and URL '{bookmark.Url}' is invalid and will be skipped."]);
            }
            else
            {
                Bookmark? targetBookmark
                    = _bookmarks.FirstOrDefault(b => b.Name.Equals(bookmark.Name,
                                                                   StringComparison.OrdinalIgnoreCase) || b.Url.Equals(bookmark.Url, StringComparison.OrdinalIgnoreCase));
                if (targetBookmark is not null && isMerging)
                {
                    _ = _bookmarks.Remove(targetBookmark);
                }

                _bookmarks.Add(bookmark);
                count += 1;
            }

            Helper.ShowSuccessMessage([$"{count} bookmarks successfully {(isMerging ? "merged" : "added")}!"]);
        }
    }

    /// <summary>Determines whether an input is an absolute HTTP or HTTPS URL.</summary>
    /// <param name="input">The URL to validate.</param>
    /// <returns><see langword="true"/> when the input is a valid absolute HTTP or HTTPS URL; otherwise, <see langword="false"/>.</returns>
    private static bool IsValidWebUrl(string input) => Uri.TryCreate(input,
                                                                     UriKind.Absolute,
                                                                     out Uri? uri)
                                                       && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    /// <summary>Gets bookmarks assigned to the requested category.</summary>
    /// <param name="category">The category name to match.</param>
    /// <returns>The bookmarks whose category matches, without regard to case.</returns>
    public IList<Bookmark> GetBookmarksByCategory(string category) => [.. _bookmarks.Where(b => b.Category.ToLower().Equals(category.ToLower()))];

    /// <summary>Finds a bookmark by name, without regard to case.</summary>
    /// <param name="name">The bookmark name to find.</param>
    /// <returns>The matching bookmark, or <see langword="null"/> when no match exists.</returns>
    public Bookmark? GetBookmarkByName(string name) => _bookmarks.FirstOrDefault(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Gets the distinct categories assigned to the current bookmarks.</summary>
    /// <returns>The distinct category names, or an empty list when there are no bookmarks.</returns>
    public IList<string> GetCategories() => _bookmarks is null || _bookmarks.Count == 0 ? [] : [.. _bookmarks.Select(static b => b.Category).Distinct()];
}
