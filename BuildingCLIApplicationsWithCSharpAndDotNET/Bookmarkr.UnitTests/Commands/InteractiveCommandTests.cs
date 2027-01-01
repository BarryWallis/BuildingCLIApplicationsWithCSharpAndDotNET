using Bookmarkr.Commands;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands;

/// <summary>Tests interactive command construction.</summary>
[TestClass]
public class InteractiveCommandTests
{
    /// <summary>Verifies interactive command construction and registration.</summary>
    [TestMethod]
    public void InteractiveCommand_CallingConstructor_RegisterInteractiveCommand()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        RootCommand rootCommand = [];

        InteractiveCommand command = new(bookmarkService, rootCommand);

        Assert.HasCount(1, rootCommand.Subcommands);
        Assert.AreSame(command, rootCommand.Subcommands[0]);
        Assert.AreEqual("interactive", command.Name);
    }
}
