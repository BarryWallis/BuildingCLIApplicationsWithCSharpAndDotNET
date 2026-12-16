using Bookmarkr.Services.BookmarkService;
using System.CommandLine;
using System.Text.Json;

namespace Bookmarkr.Commands.Export;

internal class ExportCommand : Command
{
    #region Properties
    private readonly IBookmarkService bookmarkService;
    private readonly JsonSerializerOptions jsonSerializerOptions = new() { WriteIndented = true };
    #endregion

    #region Options
    private readonly Option<FileInfo> outputFileOption = new Option<FileInfo>("--file", "-f")
    {
        Description = "The output file to which bookmarks are written",
        Required = true,
    }.AcceptLegalFileNamesOnly();
    #endregion

    #region Constructor
    public ExportCommand(IBookmarkService theBookmarkService, string name, string? description = null) : base(name, description)
    {
        bookmarkService = theBookmarkService;
        Add(outputFileOption);
        SetAction(async (parseResult, cancellationToken) =>
        {
            FileInfo outputFileInfo = parseResult.GetRequiredValue(outputFileOption);
            await OnExportCommandAsync(outputFileInfo, cancellationToken);
        });
    }
    #endregion

    #region Handler
    private async Task OnExportCommandAsync(FileInfo outputFileInfo, CancellationToken cancellationToken)
    {
        try
        {
            IList<Bookmark> bookmarks = bookmarkService.GetBookmarks();
            string json = JsonSerializer.Serialize(bookmarks, jsonSerializerOptions);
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
    #endregion

}
