using Bookmarkr.Commands.Link;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands.Link;

/// <summary>Tests link command construction and subcommand registration.</summary>
[TestClass]
public class LinkCommandTests
{
    /// <summary>Verifies that the link command is registered and has the list option.</summary>
    [TestMethod]
    public void LinkCommand_CallingClassConstructor_RegistersLinkCommandAndListAction()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        RootCommand rootCommand = [];

        LinkCommand linkCommand = new(bookmarkService, rootCommand);

        Assert.Contains(linkCommand, rootCommand.Subcommands);
        Assert.AreEqual("link", linkCommand.Name);
        Assert.HasCount(1, linkCommand.Options);
    }
}
