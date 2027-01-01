using Bookmarkr09;
using Bookmarkr09.ServiceAgents.BookmarkrSyncrServiceAgent;
using Bookmarkr09.Services.BookmarkService;
using Serilog;
using System.CommandLine;

namespace Bookmarkr09.Commands;

/// <summary>Defines the command that synchronizes local bookmarks with the remote bookmark store.</summary>
internal class SyncCommand : Command
{
    private readonly IBookmarkService _bookmarkService;
    private readonly IBookmarkrSyncrServiceAgent _bookmarkrSyncrServiceAgent;


    /// <summary>Creates and registers the bookmark synchronization command.</summary>
    /// <param name="bookmarkrSyncrServiceAgent">The remote synchronization service.</param>
    /// <param name="bookmarkService">The local bookmark service.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    public SyncCommand(IBookmarkrSyncrServiceAgent bookmarkrSyncrServiceAgent, IBookmarkService bookmarkService, Command addTo) : base("sync", "sync local and remote bookmark stores")
    {
        _bookmarkService = bookmarkService;
        _bookmarkrSyncrServiceAgent = bookmarkrSyncrServiceAgent;
        SetAction(OnSyncCommandAsync);
        addTo.Subcommands.Add(this);
    }

    /// <summary>Synchronizes bookmarks, replaces local data with the merged result, and logs failures.</summary>
    /// <param name="result">The parsed sync-command result.</param>
    private async Task OnSyncCommandAsync(ParseResult result)
    {
        IList<Bookmark> retrievedBookmarks = _bookmarkService.GetBookmarks();
        try
        {
            // Synchronization replaces the local collection only after a valid remote response.
            List<Bookmark> mergedBookmarks = (List<Bookmark>)await _bookmarkrSyncrServiceAgent.SyncBookmarksAsync(retrievedBookmarks);
            _bookmarkService.ClearAllBookmarks();
            _bookmarkService.Import(mergedBookmarks);
            Log.Information("Successfully synced bookmarks");
        }
        catch (HttpRequestException ex)
        {
            Log.Error(ex.Message);
        }
    }
}
