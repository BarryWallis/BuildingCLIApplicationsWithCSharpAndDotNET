using Bookmarkr09;

namespace Bookmarkr09.ServiceAgents.BookmarkrSyncrServiceAgent;

/// <summary>Defines operations for synchronizing local bookmarks with the remote service.</summary>
internal interface IBookmarkrSyncrServiceAgent
{
    /// <summary>Synchronizes local bookmarks with the remote bookmark store.</summary>
    /// <param name="localBookmarks">The bookmarks stored locally.</param>
    /// <returns>The merged bookmark collection returned by the remote service.</returns>
    Task<IList<Bookmark>> SyncBookmarksAsync(IList<Bookmark> localBookmarks);
}
