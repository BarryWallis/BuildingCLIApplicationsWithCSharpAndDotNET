using Bookmarkr.Options;
using Bookmarkr.Services.BookmarkService;
using Serilog;
using System.CommandLine;
using System.IO.Abstractions;
using System.Security;
using System.Text.Json;

namespace Bookmarkr.Commands;

/// <summary>Defines the command that imports bookmarks from a JSON file.</summary>
public class ImportCommand : Command
{
    private readonly IBookmarkService _bookmarkService;
    private readonly IFileSystem? _fileSystem;
    private readonly InputFileOption _inputFileOption = new();
    private readonly MergeOption _mergeOption = new();

    /// <summary>Creates and registers the bookmark import command.</summary>
    /// <param name="bookmarkService">The service used to import bookmarks.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    public ImportCommand(IBookmarkService bookmarkService, Command addTo)
        : this(bookmarkService, addTo, null, false)
    {
    }

    /// <summary>Creates and registers the bookmark import command with a file system.</summary>
    /// <param name="bookmarkService">The service used to import bookmarks.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    /// <param name="fileSystem">The file system used to read the import file.</param>
    internal ImportCommand(IBookmarkService bookmarkService, Command addTo, IFileSystem fileSystem)
        : this(bookmarkService, addTo, fileSystem, true)
    {
    }

    /// <summary>Creates the import command with an optional file system used for testing or runtime access.</summary>
    /// <param name="bookmarkService">The service used to import bookmarks.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    /// <param name="fileSystem">The optional file system abstraction.</param>
    /// <param name="initializeFileSystem">Whether to validate and initialize the supplied file system.</param>
    private ImportCommand(IBookmarkService bookmarkService, Command addTo, IFileSystem? fileSystem, bool initializeFileSystem)
        : base("import", "Import all bookmarks from a file")
    {
        if (initializeFileSystem)
        {
            ArgumentNullException.ThrowIfNull(fileSystem);
        }

        _bookmarkService = bookmarkService;
        _fileSystem = fileSystem;
        Add(_inputFileOption);
        Add(_mergeOption);
        SetAction(OnImportCommand);
        addTo.Subcommands.Add(this);
    }

    /// <summary>Reads, deserializes, and imports bookmarks from the selected file.</summary>
    /// <param name="result">The parsed import command result.</param>
    public void OnImportCommand(ParseResult result)
    {
        FileInfo fileInfo = result.GetRequiredValue(_inputFileOption);

        if (_fileSystem is not null)
        {
            OnImportCommand(result, fileInfo, _fileSystem);
            return;
        }

        OnImportCommand(result, fileInfo);
    }

    /// <summary>Reads, deserializes, and imports bookmarks using the parsed file information.</summary>
    /// <param name="result">The parsed import command result.</param>
    /// <param name="fileInfo">The parsed file information used to read the import file.</param>
    private void OnImportCommand(ParseResult? result, FileInfo fileInfo)
    {
        OnImportCommand(result, fileInfo, null);
    }

    /// <summary>Reads, deserializes, and imports bookmarks using the parsed file information.</summary>
    /// <param name="result">The parsed import command result.</param>
    /// <param name="fileInfo">The parsed file information used to read the import file.</param>
    /// <param name="fileSystem">The optional file system used to read the import file.</param>
    private void OnImportCommand(ParseResult? result, FileInfo fileInfo, IFileSystem? fileSystem)
    {
        string json;
        try
        {
            json = fileSystem is null
                ? File.ReadAllText(fileInfo.FullName)
                : fileSystem.File.ReadAllText(fileInfo.FullName);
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

        ImportBookmarks(json, result is not null && result.GetValue(_mergeOption));
    }

    /// <summary>Deserializes JSON and imports the resulting bookmarks into the bookmark service.</summary>
    /// <param name="json">The JSON text containing an array of bookmarks.</param>
    /// <param name="isMerging">Whether imported bookmarks should merge with the existing collection.</param>
    private void ImportBookmarks(string json, bool isMerging)
    {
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

        _bookmarkService.Import(bookmarks, isMerging);
    }

    /// <summary>Imports bookmarks from file-system abstraction file information.</summary>
    /// <param name="fileInfo">The file information identifying the JSON file to read.</param>
    internal void OnImportCommand(IFileInfo fileInfo)
    {
        OnImportCommand(null, new FileInfo(fileInfo.FullName), _fileSystem);
    }
}
