using Bookmarkr.Commands.Link;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands.Link;

/// <summary>Tests bookmark display command construction and behavior.</summary>
[TestClass]
public class LinkShowCommandTests
{
    /// <summary>Verifies show command construction and registration.</summary>
    [TestMethod]
    public void LinkShowCommand_CallingConstructor_RegisterShowCommand()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        LinkCommand linkCommand = new(bookmarkService, new RootCommand());

        LinkShowCommand command = new(bookmarkService, linkCommand);

        Assert.Contains(command, linkCommand.Subcommands);
        Assert.AreEqual("show", command.Name);
    }

    /// <summary>Verifies the service is queried for each supplied bookmark name.</summary>
    [TestMethod]
    public async Task LinkShowCommand_WithNames_GetsEachBookmark()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        Bookmark bookmark = new("Example", "https://example.com", "Read later");
        _ = bookmarkService.GetBookmarkByName("Example").Returns(bookmark);
        LinkCommand linkCommand = new(bookmarkService, new RootCommand());
        _ = new LinkShowCommand(bookmarkService, linkCommand);

        _ = await linkCommand.Parse(["show", "--name", "Example", "Missing"]).InvokeAsync(cancellationToken: TestContext.CancellationToken);

        _ = bookmarkService.Received(1).GetBookmarkByName("Example");
        _ = bookmarkService.Received(1).GetBookmarkByName("Missing");
    }

    public TestContext TestContext { get; set; }
}
