using Bookmarkr.Commands;
using Bookmarkr.Data;
using Bookmarkr.Services.BookmarkService;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using System.CommandLine;
using System.IO.Abstractions.TestingHelpers;

namespace Bookmarkr.UnitTests.Commands;

/// <summary>Tests bookmark import command construction and import behavior.</summary>
[TestClass]
public class ImportCommandTests
{
    public required IBookmarkService _bookmarkService;
    public required MockFileSystem _mockFileSystem;

    /// <summary>Creates substitute services and a mock file system for each test.</summary>
    [TestInitialize]
    public void TestInitialize()
    {
        string bookmarksAsJson = """
            [
              {
                "Name": "Packt Publishing",
                "Url": "https://packtpub.com/",
                "Category": "Tech Books"
              },
              {
                "Name": "Audi cars",
                "Url": "https://audi.ca",
                "Category": "See later"
              },
              {
                "Name": "LinkedIn",
                "Url": "https://www.linkedin.com/",
                "Category": "Social Media"
              }
            ]
            """;
        _mockFileSystem = new MockFileSystem(new Dictionary<string, MockFileData>
        {
        {@"bookmarks.json", new MockFileData(bookmarksAsJson)}
        });

        _bookmarkService = Substitute.For<IBookmarkService>();
    }

    /// <summary>Verifies that the import command does not create subcommands.</summary>
    [TestMethod]
    public void ImportCommand_CallingClassConstructor_EnsuresThatImportCommandHasNoSubcommands()
    {
        // Arrange 
        RootCommand rootCommand = [];
        int expectedSubCommandCount = 0;

        // Act
        ImportCommand importCommand = new(_bookmarkService, rootCommand);
        int actualSubcommandCount = importCommand.Subcommands.Count;

        // Assert
        Assert.AreEqual(expectedSubCommandCount, actualSubcommandCount);
    }

    /// <summary>Verifies that valid JSON is deserialized and passed to the bookmark service.</summary>
    [TestMethod]
    public void OnImportCommand_PassingAValidAndExistingFile_CallsImportMethodOnBookmarkService()
    {
        // Arrange
        RootCommand rootCommand = [];
        ImportCommand command = new(_bookmarkService, rootCommand, _mockFileSystem);

        // Act
        command.OnImportCommand(_mockFileSystem.FileInfo.New("bookmarks.json"));

        // Assert
        _bookmarkService.Received(1).Import(Arg.Is<IList<Bookmark>>(bookmarks =>
            bookmarks.Count == 3 &&
            bookmarks[0].Name == "Packt Publishing" && bookmarks[0].Url == "https://packtpub.com/" && bookmarks[0].Category == "Tech Books" &&
            bookmarks[1].Name == "Audi cars" && bookmarks[1].Url == "https://audi.ca" && bookmarks[1].Category == "See later" &&
            bookmarks[2].Name == "LinkedIn" && bookmarks[2].Url == "https://www.linkedin.com/" && bookmarks[2].Category == "Social Media"), false);
    }

    /// <summary>Verifies that a URL conflict updates the persisted bookmark name.</summary>
    [TestMethod]
    public void ImportCommand_Conflict_TheNameOfTheConflictingBookmarkIsUpdated()
    {
        // Arrange
        using SqliteConnection connection = new("Data Source=:memory:");
        connection.Open();
        DbContextOptions<BookmarkDbContext> options = new DbContextOptionsBuilder<BookmarkDbContext>()
            .UseSqlite(connection)
            .Options;
        using BookmarkDbContext dbContext = new(options);
        _ = dbContext.Database.EnsureCreated();
        new BookmarkService(dbContext).Import(
        [
            new Bookmark("Audi Canada", "https://audi.ca", "See later")
        ], false);
        RootCommand rootCommand = [];
        ImportCommand command = new(new BookmarkService(dbContext), rootCommand, _mockFileSystem);

        // Act
        command.OnImportCommand(_mockFileSystem.FileInfo.New("bookmarks.json"));
        IList<Bookmark> currentBookmarks = new BookmarkService(dbContext).GetBookmarks();

        // Assert
        Assert.HasCount(3, currentBookmarks);
        Assert.AreEqual("Packt Publishing", currentBookmarks[0].Name);
        Assert.AreEqual("https://packtpub.com/", currentBookmarks[0].Url);
        Assert.AreEqual("Tech Books", currentBookmarks[0].Category);
        Assert.AreEqual("Audi cars", currentBookmarks[1].Name);
        Assert.AreEqual("https://audi.ca", currentBookmarks[1].Url);
        Assert.AreEqual("See later", currentBookmarks[1].Category);
        Assert.AreEqual("LinkedIn", currentBookmarks[2].Name);
        Assert.AreEqual("https://www.linkedin.com/", currentBookmarks[2].Url);
        Assert.AreEqual("Social Media", currentBookmarks[2].Category);
    }
}