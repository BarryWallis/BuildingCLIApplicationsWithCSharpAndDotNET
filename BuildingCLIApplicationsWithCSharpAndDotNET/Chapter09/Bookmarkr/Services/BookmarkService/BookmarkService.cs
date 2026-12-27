using Bookmarkr.Data;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;
using System.Text.Json;

namespace Bookmarkr.Services.BookmarkService;

/// <summary>Manages bookmark storage, categories, and import/export operations.</summary>
public class BookmarkService(BookmarkDbContext dbContext) : IBookmarkService
{
    private readonly BookmarkDbContext _dbContext = dbContext;

    /// <summary>Adds a link with a nonblank, case-insensitively unique name and a nonblank URL.</summary>
    /// <param name="name">The name used to identify the bookmark.</param>
    /// <param name="url">The destination URL; it is checked for blankness but not URL validity.</param>
    /// <param name="category">The category assigned to the bookmark.</param>
    /// <param name="showSuccessMessage">Whether to display the success message after the link is added.</param>
    public void AddLink(string name, string url, string category, bool showSuccessMessage = true)
    {
        // Names are unique regardless of case; a duplicate leaves the existing link unchanged.
        if (GetBookmarks().Any(bookmark => string.Equals(bookmark.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            Helper.ShowWarningMessage([$"A link with the name '{name}' already exists. It will not be added",
                                       $"To update the existing link, use the command: bookmarkr link update --name {name} --url {url}"]);
            return;
        }

        _ = _dbContext.Bookmarks.Add(new Bookmark(name, url, category));
        _ = _dbContext.SaveChanges();

        if (showSuccessMessage)
        {
            Helper.ShowSuccessMessage(["Bookmark successfully added!"]);
            Console.WriteLine(_dbContext.Bookmarks.Count());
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

        Bookmark? bookmarkToRemove = _dbContext.Bookmarks.OrderBy(bookmark => EF.Property<int>(bookmark, "Id"))
                                                           .ToList()
                                                           .FirstOrDefault(bookmark => string.Equals(bookmark.Name, name, StringComparison.OrdinalIgnoreCase));
        if (bookmarkToRemove is null)
        {
            Helper.ShowWarningMessage([$"No link with the name '{name}' exists. No link was removed."]);
            return;
        }

        _ = _dbContext.Bookmarks.Remove(bookmarkToRemove);
        _ = _dbContext.SaveChanges();

        if (showSuccessMessage)
        {
            Helper.ShowSuccessMessage(["Bookmark successfully removed!"]);
        }
    }

    /// <summary>Updates an existing link, matched by name regardless of case.</summary>
    /// <param name="name">The name of the bookmark to update.</param>
    /// <param name="url">The replacement destination URL; it is checked for blankness but not URL validity.</param>
    /// <param name="category">The replacement category, or <see langword="null"/> to keep the current category.</param>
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

        Bookmark? existingBookmark = _dbContext.Bookmarks.OrderBy(bookmark => EF.Property<int>(bookmark, "Id"))
                                                           .ToList()
                                                           .FirstOrDefault(bookmark => string.Equals(bookmark.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existingBookmark is null)
        {
            Helper.ShowErrorMessage(["The 'name' to be updated cannot be found.",
                                     "You must use the 'add' command."]);
            return;
        }

        string updatedCategory = category ?? existingBookmark.Category;
        _ = _dbContext.Bookmarks.Remove(existingBookmark);
        _ = _dbContext.Bookmarks.Add(new Bookmark(name, url, updatedCategory));
        _ = _dbContext.SaveChanges();
        Helper.ShowSuccessMessage(["Bookmark successfully updated!"]);

    }

    /// <summary>Displays all bookmarks in insertion order, or a warning when none exist.</summary>
    public void ListLinks()
    {
        IList<Bookmark> bookmarks = GetBookmarks();
        if (bookmarks.Count == 0)
        {
            Helper.ShowWarningMessage(["No bookmarks have been added yet."]);
            return;
        }

        foreach (Bookmark bookmark in bookmarks)
        {
            Console.WriteLine($"Name: {bookmark.Name} | URL: {bookmark.Url} | Category: {bookmark.Category}");
        }
    }

    /// <summary>Returns the current bookmarks in insertion order.</summary>
    /// <returns>The bookmarks in insertion order.</returns>
    public IList<Bookmark> GetBookmarks() => [.. _dbContext.Bookmarks.AsNoTracking().OrderBy(bookmark => EF.Property<int>(bookmark, "Id"))];

    /// <summary>Imports a bookmark and replaces an existing bookmark that uses the same URL under another name.</summary>
    /// <param name="bookmark">The bookmark to import.</param>
    /// <returns>Details of the replaced bookmark, or <see langword="null"/> when no name conflict exists.</returns>
    public BookmarkConflictModel? Import(Bookmark bookmark)
    {
        Bookmark? conflict = _dbContext.Bookmarks.FirstOrDefault(b => b.Url == bookmark.Url && b.Name != bookmark.Name);
        if (conflict is not null)
        {
            BookmarkConflictModel conflictModel = new(conflict.Name, bookmark.Name, bookmark.Url);
            _ = _dbContext.Bookmarks.Remove(conflict);
            _ = _dbContext.Bookmarks.Add(bookmark);
            _ = _dbContext.SaveChanges();
            return conflictModel;
        }

        _ = _dbContext.Bookmarks.Add(bookmark);
        _ = _dbContext.SaveChanges();
        return null;
    }

    /// <summary>Imports valid bookmarks, replacing the current collection unless merging is requested.</summary>
    /// <param name="bookmarks">The bookmarks to import.</param>
    /// <param name="isMerging">Whether imported bookmarks should be merged with existing bookmarks.</param>
    public void Import(IList<Bookmark> bookmarks, bool isMerging = false)
    {
        if (!isMerging)
        {
            _dbContext.Bookmarks.RemoveRange(_dbContext.Bookmarks.ToList());
        }

        int count = 0;
        foreach (Bookmark bookmark in bookmarks)
        {
            if (string.IsNullOrWhiteSpace(bookmark.Name) || string.IsNullOrWhiteSpace(bookmark.Url) || !IsValidWebUrl(bookmark.Url))
            {
                Helper.ShowWarningMessage([$"The bookmark with name '{bookmark.Name}' and URL '{bookmark.Url}' is invalid and will be skipped."]);
            }
            else
            {
                Bookmark? targetBookmark = _dbContext.Bookmarks.OrderBy(existing => EF.Property<int>(existing, "Id"))
                                                                  .ToList()
                                                                  .FirstOrDefault(existing => string.Equals(existing.Name, bookmark.Name, StringComparison.OrdinalIgnoreCase)
                                                                                              || string.Equals(existing.Url, bookmark.Url, StringComparison.OrdinalIgnoreCase));
                if (targetBookmark is not null && isMerging)
                {
                    _ = _dbContext.Bookmarks.Remove(targetBookmark);
                }

                _ = _dbContext.Bookmarks.Add(bookmark);
                count += 1;
            }

        }

        _ = _dbContext.SaveChanges();
        Helper.ShowSuccessMessage([$"{count} bookmarks successfully {(isMerging ? "merged" : "added")}!"]);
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
    public IList<Bookmark> GetBookmarksByCategory(string category) => [.. GetBookmarks()
        .Where(bookmark => bookmark.Category.ToLower().Equals(category.ToLower()))];

    /// <summary>Finds a bookmark by name, without regard to case.</summary>
    /// <param name="name">The bookmark name to find.</param>
    /// <returns>The matching bookmark, or <see langword="null"/> when no match exists.</returns>
    public Bookmark? GetBookmarkByName(string name) => GetBookmarks()
        .FirstOrDefault(bookmark => string.Equals(bookmark.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Gets the distinct categories assigned to the current bookmarks.</summary>
    /// <returns>The distinct category names, or an empty list when there are no bookmarks.</returns>
    public IList<string> GetCategories() => [.. GetBookmarks().Select(static bookmark => bookmark.Category).Distinct()];

    /// <summary>Prompts for a path and exports all bookmarks with progress feedback.</summary>
    public void ExportBookmarks()
    {
        // Ask for the outputFilePath
        string outputFilePath = AnsiConsole.Prompt(new TextPrompt<string>("Please provide the output file name (default: 'bookmarks.json')").DefaultValue("bookmarks.json"));

        // Export the bookmarks to the specified file, while showing progress.
        AnsiConsole.Progress()
                   .AutoRefresh(true)       // Turns on auto refresh
                   .AutoClear(false)        // Avoids removing the task list when completed
                   .HideCompleted(false)    // Avoids hiding tasks as they are completed
                   .Columns([new TaskDescriptionColumn(),    // Shows the task description

                             new ProgressBarColumn(),        // Shows the progress bar
                             new PercentageColumn(),         // Shows the current percentage
                             new RemainingTimeColumn(),      // Shows the remaining time
                             new SpinnerColumn(),            // Shows the spinner, indicating that the operation is ongoing
                            ])
                   .Start(context =>
                   {
                       // Get the list of all bookmarks
                       IList<Bookmark> bookmarks = GetBookmarks();

                       // Export the bookmarks to the file
                       // 1. Create the task
                       ProgressTask? task = context.AddTask("[yellow]exporting all bookmarks to file...[/]");

                       // 2. Set the total steps for the progress bar
                       task.MaxValue = bookmarks.Count;

                       // 3. Open the file for writing
                       using StreamWriter writer = new(outputFilePath);
                       while (!context.IsFinished)
                       {
                           foreach (Bookmark bookmark in bookmarks)
                           {
                               // 3.1. Serialize the current bookmark as JSON and write it to the file asynchronously
                               writer.WriteLine(JsonSerializer.Serialize(bookmark));

                               // 3.2. Increment the progress bar
                               task.Increment(1);

                               // 3.3. Slow down the process so we can see the progress (since this operation is not that much time-consuming)
                               Thread.Sleep(1500);
                           }
                       }
                   });
        AnsiConsole.MarkupLine("[green]All bookmarks have been successfully exported![/]");
    }

    /// <summary>Displays bookmarks grouped by category in a Spectre.Console tree.</summary>
    public void ViewBookmarks()
    {
        // Create the tree
        Tree root = new("Bookmarks");

        // Add some nodes
        TreeNode techBooksCategory = root.AddNode("[yellow]Tech Books[/]");
        TreeNode carsCategory = root.AddNode("[yellow]Cars[/]");
        TreeNode socialMediaCategory = root.AddNode("[yellow]Social Media[/]");
        TreeNode cookingCategory = root.AddNode("[yellow]Cooking[/]");

        // add bookmarks for the Tech Book category
        IList<Bookmark> techBooks = GetBookmarksByCategory("Tech Books");
        foreach (Bookmark techBook in techBooks)
        {
            _ = techBooksCategory.AddNode($"{techBook.Name} | {techBook.Url}");
        }

        // Add bookmarks for the Cars category
        IList<Bookmark> cars = GetBookmarksByCategory("Cars");
        foreach (Bookmark car in cars)
        {
            _ = carsCategory.AddNode($"{car.Name} | {car.Url}");
        }

        // Add bookmarks for the Social Media category
        IList<Bookmark> socialMedias = GetBookmarksByCategory("Social Media");
        foreach (Bookmark socialMedia in socialMedias)
        {
            _ = socialMediaCategory.AddNode($"{socialMedia.Name} | {socialMedia.Url}");
        }

        // Add bookmarks for the Cooking category
        IList<Bookmark> cookings = GetBookmarksByCategory("Cooking");
        foreach (Bookmark cooking in cookings)
        {
            _ = cookingCategory.AddNode($"{cooking.Name} | {cooking.Url}");
        }

        // Render the tree
        AnsiConsole.Write(root);
    }

    /// <summary>Removes every bookmark from the database.</summary>
    public void ClearAllBookmarks()
    {
        _dbContext.Bookmarks.RemoveRange(_dbContext.Bookmarks);
        _ = _dbContext.SaveChanges();
    }
}
