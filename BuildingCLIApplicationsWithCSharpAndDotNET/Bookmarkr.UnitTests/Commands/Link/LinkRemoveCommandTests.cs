using Bookmarkr.Commands.Link;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands.Link;

/// <summary>Tests bookmark removal command construction and behavior.</summary>
[TestClass]
public class LinkRemoveCommandTests
{
    /// <summary>Verifies removal command construction and registration.</summary>
    [TestMethod]
    public void LinkRemoveCommand_CallingConstructor_RegisterRemoveCommand()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        LinkCommand linkCommand = new(bookmarkService, new RootCommand());

        LinkRemoveCommand command = new(bookmarkService, linkCommand);

        Assert.Contains(command, linkCommand.Subcommands);
        Assert.AreEqual("remove", command.Name);
    }

    /// <summary>Verifies every supplied name is passed to the bookmark service.</summary>
    [TestMethod]
    public async Task LinkRemoveCommand_WithNames_RemovesEachBookmark()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        LinkCommand linkCommand = new(bookmarkService, new RootCommand());
        _ = new LinkRemoveCommand(bookmarkService, linkCommand);

        _ = await linkCommand.Parse(["remove", "--name", "One", "Two"]).InvokeAsync(cancellationToken: TestContext.CancellationToken);

        bookmarkService.Received(1).RemoveLink("One", true);
        bookmarkService.Received(1).RemoveLink("Two", true);
    }

    public TestContext TestContext { get; set; }
}
