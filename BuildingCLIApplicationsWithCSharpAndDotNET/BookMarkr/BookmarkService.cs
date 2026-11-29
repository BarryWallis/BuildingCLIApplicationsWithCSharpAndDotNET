using System.Text.Json;

namespace BookMarkr;

/// <summary>Manages bookmarks in memory and provides explicit file read and write operations.</summary>
internal class BookmarkService
{
    private const string BookmarkFileName = "bookmarkr.dat";
    private readonly List<Bookmark> _bookmarks = ReadBookmarks();

    /// <summary>Reads bookmarks as JSON from bookmarkr.dat in the current working directory.</summary>
    /// <returns>The bookmarks stored in the file or an empty list if there is no file.</returns>
    /// <exception cref="JsonException">The file does not contain a valid bookmark list.</exception>
    internal static List<Bookmark> ReadBookmarks()
    {
        string json;
        try
        {
            json = File.ReadAllText(BookmarkFileName);

        }
        catch (FileNotFoundException)
        {
            return [];
        }        
        
        return JsonSerializer.Deserialize<List<Bookmark>>(json)
            ?? throw new JsonException("The bookmark file must contain a list of bookmarks.");
    }

    /// <summary>Writes bookmarks as JSON to bookmarkr.dat in the current working directory, replacing its contents.</summary>
    internal void WriteBookmarks()
    {
        string json = JsonSerializer.Serialize(_bookmarks);
        File.WriteAllText(BookmarkFileName, json);
    }

    /// <summary>Adds a link with a nonblank, case-insensitively unique name and a nonblank URL.</summary>
    /// <param name="name">The name used to identify the bookmark.</param>
    /// <param name="url">The destination URL; it is checked for blankness but not URL validity.</param>
    /// <param name="showSuccessMessage">Whether to display the success message after the link is added.</param>
    internal void AddLink(string name, string url, bool showSuccessMessage = true)
    {
        // Validate inputs here as well as requiring options at the command line.
        if (string.IsNullOrWhiteSpace(name))
        {
            Helper.ShowErrorMessage(["the 'name' for the link is not provided. The expected syntax is:", "bookmarkr link add --name <name> --url <url>"]);
            return;
        }

        if (string.IsNullOrWhiteSpace(url))
        {
            Helper.ShowErrorMessage(["the 'url' for the link is not provided. The expected syntax is:", "bookmarkr link add --name <name> --url <url>"]);
            return;
        }

        // Names are unique regardless of case; a duplicate leaves the existing link unchanged.
        if (_bookmarks.Any(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            Helper.ShowWarningMessage([$"A link with the name '{name}' already exists. It will not be added",
                                       $"To update the existing link, use the command: bookmarkr link update --name {name} --url {url}"]);
            return;
        }

        _bookmarks.Add(new Bookmark { Name = name, Url = url });

        if (showSuccessMessage)
        {
            Helper.ShowSuccessMessage(["Bookmark successfully added!"]);
        }
    }

    /// <summary>Removes a link with a case-insensitively matching name.</summary>
    /// <param name="name">The name of the bookmark to remove.</param>
    /// <param name="showSuccessMessage">Whether to display the success or warning message for the operation.</param>
    internal void RemoveLink(string name, bool showSuccessMessage = true)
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

        _bookmarks.Remove(bookmarkToRemove);

        if (showSuccessMessage)
        {
            Helper.ShowSuccessMessage(["Bookmark successfully removed!"]);
        }
    }

    /// <summary>Updates the URL of an existing link, matched by name regardless of case.</summary>
    /// <param name="name">The name of the bookmark to update.</param>
    /// <param name="url">The replacement destination URL; it is checked for blankness but not URL validity.</param>
    internal void UpdateLink(string name, string url)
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

        if (_bookmarks.FirstOrDefault(b=>b.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is null)
        {
            Helper.ShowErrorMessage(["The 'name' to be updated cannot be found.",
                                     "You must use the 'add' command."]);
            return;
        }

        RemoveLink(name, false);
        AddLink(name, url, false);
        Helper.ShowSuccessMessage(["Bookmark successfully updated!"]);

    }

    /// <summary>Displays all bookmarks in insertion order, or a warning when none exist.</summary>
    internal void ListLinks()
    {
        if (_bookmarks.Count == 0)
        {
            Helper.ShowWarningMessage(["No bookmarks have been added yet."]);
            return;
        }

        foreach (Bookmark bookmark in _bookmarks)
        {
            Console.WriteLine($"# {bookmark.Name}");
            Console.WriteLine(bookmark.Url);
        }
    }
}
