using Bookmarkr09;
using Bookmarkr09.Options;
using Bookmarkr09.Services.BookmarkService;
using Serilog;
using System.CommandLine;
using System.Security;
using System.Text.Json;

namespace Bookmarkr09.Commands;

/// <summary>Defines the command that imports bookmarks from a JSON file.</summary>
internal class ImportCommand : Command
{
    private readonly IBookmarkService _bookmarkService;
    private readonly InputFileOption _inputFileOption = new();
    private readonly MergeOption _mergeOption = new();

    /// <summary>Creates and registers the bookmark import command.</summary>
    /// <param name="bookmarkService">The service used to import bookmarks.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    public ImportCommand(IBookmarkService bookmarkService, Command addTo) : base("import", "Import all bookmarks from a file")
    {
        _bookmarkService = bookmarkService;
        Add(_inputFileOption);
        Add(_mergeOption);
        SetAction(OnImportCommand);
        addTo.Subcommands.Add(this);
    }

    /// <summary>Reads, deserializes, and imports bookmarks from the selected file.</summary>
    /// <param name="result">The parsed import command result.</param>
    private void OnImportCommand(ParseResult result)
    {
        string json;
        try
        {
            json = File.ReadAllText(result.GetRequiredValue(_inputFileOption).FullName);
        }
        catch (ArgumentNullException ex)
        {
            Log.Error(ex, "Import filename should never be null");
            return;
        }
        catch (ArgumentException ex)
        {
            Log.Error(ex, "Unknown error on import filename | {ErrorMessage}", ex.Message);
            return;
        }
        catch (FileNotFoundException ex)
        {
            Log.Error(ex, "Import filename not found | {FileName}", ex.FileName);
            return;
        }
        catch (DirectoryNotFoundException ex)
        {
            Log.Error(ex, "Import directory not found | {ErrorMessage}", ex.Message);
            return;
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.Error(ex, "Unauthorized access to import file | {ErrorMessage}", ex.Message);
            return;
        }
        catch (PathTooLongException ex)
        {
            Log.Error(ex, "Import file path too long | {ErrorMessage}", ex.Message);
            return;
        }
        catch (NotSupportedException ex)
        {
            Log.Error(ex, "Import file cannot be read | {ErrorMessage}", ex.Message);
            return;
        }
        catch (SecurityException ex)
        {
            Log.Error(ex, "Security error while accessing import file | {ErrorMessage}", ex.Message);
            return;
        }
        catch (IOException ex)
        {
            Log.Error(ex, "IO error while accessing import file | {ErrorMessage}", ex.Message);
            return;
        }

        List<Bookmark> bookmarks;
        try
        {
            bookmarks = JsonSerializer.Deserialize<List<Bookmark>>(json) ?? [];
            IList<Bookmark> existingBookmarks = _bookmarkService.GetBookmarks();
            foreach (Bookmark bookmark in bookmarks)
            {
                // Log URL conflicts before the service applies the merge or replacement rules.
                Bookmark? conflict = existingBookmarks.FirstOrDefault(existing => existing.Url == bookmark.Url && existing.Name != bookmark.Name);
                if (conflict is not null)
                {
                    Log.Information("Bookmark updated | name changed from '{OldName}' to '{NewName}' for URL '{Url}'",
                        conflict.Name, bookmark.Name, bookmark.Url);
                }
            }
        }
        catch (JsonException ex)
        {
            Log.Error(ex, "The input file is not valid JSON | {ErrorMessage}", ex.Message);
            return;
        }

        _bookmarkService.Import(bookmarks, result.GetValue(_mergeOption));
    }

}
