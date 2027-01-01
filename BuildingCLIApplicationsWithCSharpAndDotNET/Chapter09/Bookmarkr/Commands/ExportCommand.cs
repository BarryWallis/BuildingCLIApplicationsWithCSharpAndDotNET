using Bookmarkr09;
using Bookmarkr09.Options;
using Bookmarkr09.Services.BookmarkService;
using System.CommandLine;
using System.Text.Json;

namespace Bookmarkr09.Commands;

/// <summary>Defines the command that exports bookmarks to a JSON file.</summary>
internal class ExportCommand : Command
{
    private readonly IBookmarkService _bookmarkService;
    private readonly JsonSerializerOptions _jsonSerializerOptions = new() { WriteIndented = true };

    /// <summary>Creates the export command and registers its output-file option.</summary>
    /// <param name="bookmarkService">The service providing bookmarks to export.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    public ExportCommand(IBookmarkService bookmarkService, Command addTo) : base("export", "Export all bookmarks to a file")
    {
        _bookmarkService = bookmarkService;
        OutputFileOption outputFileOption = new();
        Add(outputFileOption);
        SetAction(async (parseResult, cancellationToken) =>
        {
            FileInfo outputFileInfo = parseResult.GetRequiredValue(outputFileOption);

            await OnExportCommandAsync(outputFileInfo, cancellationToken);
        });

        addTo.Subcommands.Add(this);
    }

    /// <summary>Serializes and writes all bookmarks to the requested output file.</summary>
    /// <param name="outputFileInfo">The destination file.</param>
    /// <param name="cancellationToken">The token used to cancel the write.</param>
    private async Task OnExportCommandAsync(FileInfo outputFileInfo, CancellationToken cancellationToken)
    {
        try
        {
            // Serialize the current database snapshot once to keep its export consistent.
            IList<Bookmark> bookmarks = _bookmarkService.GetBookmarks();
            string json = JsonSerializer.Serialize(bookmarks, _jsonSerializerOptions);
            await File.WriteAllTextAsync(outputFileInfo.FullName, json, cancellationToken);
            Helper.ShowSuccessMessage([$"{bookmarks.Count} bookmarks exported."]);
        }
        catch (OperationCanceledException ex)
        {
            string requested = $"Cancellation was {(ex.CancellationToken.IsCancellationRequested ? "" : "NOT")} requested by you";
            Helper.ShowWarningMessage([$"The export operation was canceled.", requested, $"Cancellation reason: {ex.Message}"]);
        }
        catch (JsonException ex)
        {
            Helper.ShowErrorMessage([$"Failed to serialize bookmarks to JSON: {ex.Message}"]);
        }
        catch (UnauthorizedAccessException ex)
        {
            Helper.ShowErrorMessage([$"Insufficient permissions to access the file: {ex.Message}"]);
        }
        catch (DirectoryNotFoundException ex)
        {
            Helper.ShowErrorMessage([$"The file {outputFileInfo.FullName} cannot be found due to an invalid path: {ex.Message}"]);
        }
        catch (PathTooLongException ex)
        {
            Helper.ShowErrorMessage([$"The provided path exceeds the maximum length: {ex.Message}"]);
        }
        catch (Exception ex)

        {
            Helper.ShowErrorMessage([$"An unexpected exception has occurred: {ex.Message}"]);
        }
    }
}
