using Bookmarkr.Commands.Link;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands.Link;

/// <summary>Tests link command construction and subcommand registration.</summary>
[TestClass]
public class LinkCommandTests
{
    /// <summary>Verifies that the link command registers the add command as its subcommand.</summary>
    [TestMethod]
    public void LinkCommand_CallingClassConstructor_EnsuresThatLinkAddCommandIsTheOnlySubCommandOfLinkCommand()
    {
        // Arrange 
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        IHttpClientFactory httpClientFactory = Substitute.For<IHttpClientFactory>();
        RootCommand rootCommand = [];

        // Act
        LinkCommand linkCommand = new(bookmarkService, rootCommand);
        LinkAddCommand expectedSubCommand = new(bookmarkService, httpClientFactory, linkCommand);
        Command actualSubcommand = linkCommand.Subcommands[0];

        // Assert
        Assert.HasCount(1, linkCommand.Subcommands);
        Assert.AreSame(expectedSubCommand, linkCommand.Subcommands[0]);
        Assert.AreSequenceEqual(actualSubcommand.Aliases.ToList(), [.. expectedSubCommand.Aliases]);
        Assert.AreEqual(actualSubcommand.Description, expectedSubCommand.Description);
    }
}
