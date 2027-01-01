using Bookmarkr.Commands;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands;

/// <summary>Tests bookmark update command construction and behavior.</summary>
[TestClass]
public class UpdateLinkCommandTests
{
    /// <summary>Verifies update command construction and registration.</summary>
    [TestMethod]
    public void UpdateLinkCommand_CallingConstructor_RegisterUpdateCommand()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        RootCommand rootCommand = [];

        UpdateLinkCommand command = new(bookmarkService, rootCommand);

        Assert.HasCount(1, rootCommand.Subcommands);
        Assert.AreSame(command, rootCommand.Subcommands[0]);
        Assert.AreEqual("update", command.Name);
    }

    /// <summary>Verifies a shared category is applied to every updated bookmark.</summary>
    [TestMethod]
    public async Task OnUpdateLinkCommand_WithSharedCategory_UpdatesEveryBookmark()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        RootCommand rootCommand = [];
        _ = new UpdateLinkCommand(bookmarkService, rootCommand);

        ParseResult parseResult = rootCommand.Parse([
            "update", "--name", "One", "Two", "--url", "https://one.example", "https://two.example", "--category", "Read later"
        ]);
        _ = await parseResult.InvokeAsync(cancellationToken: TestContext.CancellationToken);

        bookmarkService.Received(1).UpdateLink("One", "https://one.example", "Read later");
        bookmarkService.Received(1).UpdateLink("Two", "https://two.example", "Read later");
    }

    public TestContext TestContext { get; set; }
}
