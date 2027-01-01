using Bookmarkr.Commands;
using Bookmarkr.ServiceAgents.BookmarkrSyncrServiceAgent;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands;

/// <summary>Tests bookmark synchronization command construction and behavior.</summary>
[TestClass]
public class SyncCommandTests
{
    /// <summary>Verifies sync command construction and registration.</summary>
    [TestMethod]
    public void SyncCommand_CallingConstructor_RegisterSyncCommand()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        IBookmarkrSyncrServiceAgent agent = Substitute.For<IBookmarkrSyncrServiceAgent>();
        RootCommand rootCommand = [];

        SyncCommand command = new(agent, bookmarkService, rootCommand);

        Assert.HasCount(1, rootCommand.Subcommands);
        Assert.AreSame(command, rootCommand.Subcommands[0]);
        Assert.AreEqual("sync", command.Name);
    }

    /// <summary>Verifies successful synchronization replaces local bookmarks.</summary>
    [TestMethod]
    public async Task OnSyncCommandAsync_WithRemoteBookmarks_ReplacesLocalBookmarks()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        IList<Bookmark> local = [new Bookmark("Local", "https://local.example", "No category")];
        IList<Bookmark> remote = [new Bookmark("Remote", "https://remote.example", "Read later")];
        _ = bookmarkService.GetBookmarks().Returns(local);
        IBookmarkrSyncrServiceAgent agent = Substitute.For<IBookmarkrSyncrServiceAgent>();
        _ = agent.SyncBookmarksAsync(local).Returns(remote);
        RootCommand rootCommand = [];
        SyncCommand command = new(agent, bookmarkService, rootCommand);

        _ = await rootCommand.Parse(["sync"]).InvokeAsync(cancellationToken: TestContext.CancellationToken);

        bookmarkService.Received(1).ClearAllBookmarks();
        bookmarkService.Received(1).Import(Arg.Is<IList<Bookmark>>(items => items.Count == 1 && items[0].Name == "Remote"), false);
    }

    public TestContext TestContext { get; set; }
}
