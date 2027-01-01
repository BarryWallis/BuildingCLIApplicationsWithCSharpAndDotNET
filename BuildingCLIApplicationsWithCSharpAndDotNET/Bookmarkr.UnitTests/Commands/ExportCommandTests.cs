using Bookmarkr.Commands;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands;

/// <summary>Tests bookmark export command construction and behavior.</summary>
[TestClass]
public class ExportCommandTests
{
    /// <summary>Verifies export command construction and registration.</summary>
    [TestMethod]
    public void ExportCommand_CallingConstructor_RegisterExportCommand()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        RootCommand rootCommand = [];

        ExportCommand command = new(bookmarkService, rootCommand);

        Assert.HasCount(1, rootCommand.Subcommands);
        Assert.AreSame(command, rootCommand.Subcommands[0]);
        Assert.AreEqual("export", command.Name);
    }

    /// <summary>Verifies exporting serializes and writes the bookmark collection.</summary>
    [TestMethod]
    public async Task OnExportCommandAsync_WithBookmarks_WritesJsonFile()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        _ = bookmarkService.GetBookmarks().Returns([
            new Bookmark("Example", "https://example.com", "Read later")
        ]);
        RootCommand rootCommand = [];
        ExportCommand command = new(bookmarkService, rootCommand);
        string filePath = Path.Combine(Path.GetTempPath(), $"bookmarkr-{Guid.NewGuid():N}.json");

        try
        {
            await command.OnExportCommandAsync(new FileInfo(filePath), CancellationToken.None);

            Assert.IsTrue(File.Exists(filePath));
            Assert.Contains("Example", await File.ReadAllTextAsync(filePath, TestContext.CancellationToken));
            _ = bookmarkService.Received(1).GetBookmarks();
        }
        finally
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }

    public TestContext TestContext { get; set; }
}
