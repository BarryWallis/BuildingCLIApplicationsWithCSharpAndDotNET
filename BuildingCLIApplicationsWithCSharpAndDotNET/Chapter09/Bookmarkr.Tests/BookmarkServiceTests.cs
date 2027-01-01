using Bookmarkr09.Data;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;
using System.Collections;
using System.Reflection;

namespace Bookmarkr09.Tests;

/// <summary>Verifies bookmark service construction, data operations, and file persistence behavior.</summary>
[TestClass]
[DoNotParallelize]
public sealed class BookmarkServiceTests
{
    private static readonly Assembly Application = Assembly.Load("Bookmarkr09");
    private static readonly Type ServiceType = Application.GetType("Bookmarkr09.Services.BookmarkService.BookmarkService", throwOnError: true)!;
    private static readonly Type BookmarkType = Application.GetType("Bookmarkr09.Bookmark", throwOnError: true)!;
    private static readonly string NewLine = Environment.NewLine;
    private static readonly string[] expected = ["Tech Books", "Cars", "Cooking", "Social Media"];
    private static readonly string[] expectedArray = ["Tech Books", "Cars", "Cooking", "Social Media"];

    /// <summary>Verifies the constructor seeds default bookmarks and categories scenario.</summary>
    [TestMethod]

    public void Constructor_SeedsDefaultBookmarksAndCategories()
    {
        object service = NewService;
        IList bookmarks = GetBookmarks(service);

        Assert.HasCount(13, bookmarks);
        AssertBookmark(bookmarks[0]!, "Packt Publishing", "https://packtpub.com/", "Tech Books");
        Assert.AreSequenceEqual(expected, [.. GetCategories(service).Cast<string>()]);
    }

    /// <summary>Verifies the add link adds bookmark and honors success flag scenario.</summary>
    [TestMethod]

    public void AddLink_AddsBookmarkAndHonorsSuccessFlag()
    {
        object service = NewService;
        string output = Capture(() => Invoke(service, "AddLink", "Docs", "https://example.test/docs", "Work", false));

        Assert.AreEqual(string.Empty, output);
        AssertBookmark(GetBookmarks(service)[^1]!, "Docs", "https://example.test/docs", "Work");
    }

    /// <summary>Verifies the add link duplicate URL ignoring case leaves existing bookmark unchanged.</summary>
    [TestMethod]

    public void AddLink_DuplicateUrlIgnoringCase_LeavesExistingBookmarkUnchanged()
    {
        object service = NewService;
        string output = Capture(() => Invoke(service, "AddLink", "Other name", "HTTPS://PACKTPUB.COM/", "Other", false));

        Assert.Contains("already exists", output);
        Assert.HasCount(13, GetBookmarks(service));
        AssertBookmark(GetBookmarks(service)[0]!, "Packt Publishing", "https://packtpub.com/", "Tech Books");
    }

    /// <summary>Verifies equal names with different URLs are allowed.</summary>
    [TestMethod]

    public void AddLink_SameNameWithDifferentUrl_AddsBookmark()
    {
        object service = NewService;
        string output = Capture(() => Invoke(service, "AddLink", "Packt Publishing", "https://example.test/packt", "Other", false));

        Assert.AreEqual(string.Empty, output);
        Assert.HasCount(14, GetBookmarks(service));
        AssertBookmark(GetBookmarks(service)[^1]!, "Packt Publishing", "https://example.test/packt", "Other");
    }

    /// <summary>Verifies the service accepts a blank name when called directly.</summary>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankNameIsAcceptedByDirectServiceCall(string? name)
    {
        object service = NewService;

        _ = Invoke(service, "AddLink", name, "https://example.test/new", "Work", false);

        AssertBookmark(GetBookmarks(service)[^1]!, name, "https://example.test/new", "Work");
    }

    /// <summary>Verifies the service accepts a blank URL when called directly.</summary>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankUrlIsAcceptedByDirectServiceCall(string? url)
    {
        object service = NewService;

        _ = Invoke(service, "AddLink", "New", url, "Work", false);

        AssertBookmark(GetBookmarks(service)[^1]!, "New", url, "Work");
    }

    /// <summary>Verifies removal reports blank names and leaves bookmarks unchanged.</summary>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void RemoveLink_BlankName_ReportsErrorAndPreservesState(string? name)
    {
        object service = NewService;
        string output = Capture(() => Invoke(service, "RemoveLink", name, false));

        Assert.Contains("name", output);
        Assert.HasCount(13, GetBookmarks(service));
    }

    /// <summary>Verifies the remove link missing name reports warning and preserves state scenario.</summary>
    [TestMethod]

    public void RemoveLink_MissingName_ReportsWarningAndPreservesState()
    {
        object service = NewService;
        string output = Capture(() => Invoke(service, "RemoveLink", "missing", false));

        Assert.Contains("No link with the name 'missing' exists", output);
        Assert.HasCount(13, GetBookmarks(service));
    }

    /// <summary>Verifies removal matches names without regard to case and honors message settings.</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void RemoveLink_ExistingNameIgnoringCase_RemovesOnlyMatchAndHonorsMessage(bool showSuccess)
    {
        object service = NewService;
        string output = Capture(() => Invoke(service, "RemoveLink", "PACKT PUBLISHING", showSuccess));

        Assert.AreEqual(showSuccess, output.Contains("Bookmark successfully removed!", StringComparison.Ordinal));
        Assert.IsNull(Invoke(service, "GetBookmarkByName", "Packt Publishing"));
        Assert.HasCount(12, GetBookmarks(service));
    }

    /// <summary>Verifies invalid update inputs report errors without changing existing bookmarks.</summary>
    [TestMethod]
    [DataRow(null, "https://example.test/new", "New category", "The 'name' for the link is not provided.")]
    [DataRow("", "https://example.test/new", "New category", "The 'name' for the link is not provided.")]
    [DataRow(" \t", "https://example.test/new", "New category", "The 'name' for the link is not provided.")]
    [DataRow("Packt Publishing", null, "New category", "The 'url' for the link is not provided.")]
    [DataRow("Packt Publishing", "", "New category", "The 'url' for the link is not provided.")]
    [DataRow("Packt Publishing", " \t", "New category", "The 'url' for the link is not provided.")]
    [DataRow("missing", "https://example.test/new", "New category", "cannot be found")]
    public void UpdateLink_InvalidInputs_ReportsErrorAndPreservesState(string? name, string? url, string? category, string expectedMessage)
    {
        object service = NewService;
        string output = Capture(() => Invoke(service, "UpdateLink", name, url, category));

        Assert.Contains(expectedMessage, output);
        AssertBookmark(GetBookmarks(service)[0]!, "Packt Publishing", "https://packtpub.com/", "Tech Books");
        Assert.HasCount(13, GetBookmarks(service));
    }

    /// <summary>Verifies the update link matches name ignoring case replaces url and preserves null category scenario.</summary>
    [TestMethod]

    public void UpdateLink_MatchesNameIgnoringCase_ReplacesUrlAndPreservesNullCategory()
    {
        object service = NewService;
        _ = Capture(() => Invoke(service, "UpdateLink", "PACKT PUBLISHING", "new-url", null));
        IList bookmarks = GetBookmarks(service);

        Assert.HasCount(13, bookmarks);
        AssertBookmark(bookmarks[^1]!, "PACKT PUBLISHING", "new-url", "Tech Books");
        AssertBookmark(Invoke(service, "GetBookmarkByName", "Packt Publishing")!, "PACKT PUBLISHING", "new-url", "Tech Books");
    }

    /// <summary>Verifies the update link non null category replaces existing category scenario.</summary>
    [TestMethod]

    public void UpdateLink_NonNullCategory_ReplacesExistingCategory()
    {
        object service = NewService;
        _ = Capture(() => Invoke(service, "UpdateLink", "Packt Publishing", "new-url", "Reading"));

        AssertBookmark(GetBookmarks(service)[^1]!, "Packt Publishing", "new-url", "Reading");
    }

    /// <summary>Verifies the list links empty service reports warning scenario.</summary>
    [TestMethod]

    public void ListLinks_EmptyService_ReportsWarning()
    {
        object service = NewService;
        _ = Invoke(service, "Import", CreateBookmarkList(), false);
        string output = Capture(() => Invoke(service, "ListLinks"));

        Assert.Contains("No bookmarks have been added yet.", output);
    }

    /// <summary>Verifies the list links prints every field in insertion order scenario.</summary>
    [TestMethod]

    public void ListLinks_PrintsEveryFieldInInsertionOrder()
    {
        object service = NewService;
        string output = Capture(() => Invoke(service, "ListLinks"));

        Assert.Contains("Name: Packt Publishing | URL: https://packtpub.com/ | Category: Tech Books", output);
        Assert.IsLessThan(output.IndexOf("Name: Audi cars", StringComparison.Ordinal), output.IndexOf("Name: Packt Publishing", StringComparison.Ordinal));
    }

    /// <summary>Verifies the get bookmark by name is case insensitive and returns null for missing scenario.</summary>
    [TestMethod]

    public void GetBookmarkByName_IsCaseInsensitiveAndReturnsNullForMissing()
    {
        object service = NewService;
        object found = Invoke(service, "GetBookmarkByName", "pAcKt PuBlIsHiNg")!;

        AssertBookmark(found, "Packt Publishing", "https://packtpub.com/", "Tech Books");
        Assert.IsNull(Invoke(service, "GetBookmarkByName", "absent"));
    }

    /// <summary>Verifies the get bookmarks by category is case insensitive and returns only matches scenario.</summary>
    [TestMethod]

    public void GetBookmarksByCategory_IsCaseInsensitiveAndReturnsOnlyMatches()
    {
        object service = NewService;
        IList matches = (IList)Invoke(service, "GetBookmarksByCategory", "cOoKiNg")!;

        Assert.HasCount(2, matches);
        Assert.IsTrue(matches.Cast<object>().All(item => (string)item.GetType().GetProperty("Category")!.GetValue(item)! == "Cooking"));
    }

    /// <summary>Verifies the get categories empty collection returns empty list scenario.</summary>
    [TestMethod]

    public void GetCategories_EmptyCollectionReturnsEmptyList()
    {
        object service = NewService;
        _ = Invoke(service, "Import", CreateBookmarkList(), false);

        Assert.IsEmpty(GetCategories(service));
    }

    /// <summary>Verifies the get categories returns distinct categories in first seen order scenario.</summary>
    [TestMethod]

    public void GetCategories_ReturnsDistinctCategoriesInFirstSeenOrder()
    {
        object service = NewService;
        Assert.AreSequenceEqual(expectedArray, [.. GetCategories(service).Cast<string>()]);
    }

    /// <summary>Verifies the import same url under new name replaces old bookmark and returns conflict scenario.</summary>
    [TestMethod]

    public void Import_SameUrlUnderNewName_ReplacesOldBookmarkAndReturnsConflict()
    {
        object service = NewService;
        object imported = NewBookmark("Renamed Packt", "https://packtpub.com/", "Reading");

        object conflict = Invoke(service, "Import", imported)!;
        IList bookmarks = GetBookmarks(service);

        Assert.AreEqual("Packt Publishing", conflict.GetType().GetProperty("OldName")!.GetValue(conflict));
        Assert.AreEqual("Renamed Packt", conflict.GetType().GetProperty("NewName")!.GetValue(conflict));
        Assert.AreEqual("https://packtpub.com/", conflict.GetType().GetProperty("Url")!.GetValue(conflict));
        Assert.IsNull(Invoke(service, "GetBookmarkByName", "Packt Publishing"));
        AssertBookmark(bookmarks[^1]!, "Renamed Packt", "https://packtpub.com/", "Reading");
        Assert.HasCount(13, bookmarks);
    }

    /// <summary>Verifies the import new url appends and returns no conflict scenario.</summary>
    [TestMethod]

    public void Import_NewUrl_AppendsAndReturnsNoConflict()
    {
        object service = NewService;

        Assert.IsNull(Invoke(service, "Import", NewBookmark("New", "https://example.test/new", "Reading")));
        AssertBookmark(GetBookmarks(service)[^1]!, "New", "https://example.test/new", "Reading");
    }

    /// <summary>Verifies the import same name and url appends without conflict scenario.</summary>
    [TestMethod]

    public void Import_SameNameAndUrl_AppendsWithoutConflict()
    {
        object service = NewService;
        object imported = NewBookmark("Packt Publishing", "https://packtpub.com/", "Reading");

        Assert.IsNull(Invoke(service, "Import", imported));
        Assert.HasCount(14, GetBookmarks(service));
        AssertBookmark(GetBookmarks(service)[^1]!, "Packt Publishing", "https://packtpub.com/", "Reading");
    }

    /// <summary>Verifies the import batch without merge replaces collection and skips invalid bookmarks scenario.</summary>
    [TestMethod]

    public void Import_BatchWithoutMerge_ReplacesCollectionAndSkipsInvalidBookmarks()
    {
        object service = NewService;
        IList imported = CreateBookmarkList(
            NewBookmark("HTTP", "http://example.test/", "Web"),
            NewBookmark("HTTPS", "https://example.test/", "Secure"),
            NewBookmark("FTP", "ftp://example.test/", "Invalid"),
            NewBookmark("Blank URL", " ", "Invalid"));
        string output = Capture(() => Invoke(service, "Import", imported, false));
        IList bookmarks = GetBookmarks(service);

        Assert.HasCount(2, bookmarks);
        AssertBookmark(bookmarks[0]!, "HTTP", "http://example.test/", "Web");
        AssertBookmark(bookmarks[1]!, "HTTPS", "https://example.test/", "Secure");
        Assert.Contains("2 bookmarks successfully added!", output);
        Assert.AreEqual(1, CountOccurrences(output, "bookmarks successfully added!"));
        Assert.Contains("is invalid and will be skipped", output);
    }

    /// <summary>Verifies the import batch merge replaces existing name or url ignoring case and keeps unmatched scenario.</summary>
    [TestMethod]

    public void Import_BatchMerge_ReplacesExistingNameOrUrlIgnoringCaseAndKeepsUnmatched()
    {
        object service = NewService;
        IList imported = CreateBookmarkList(
            NewBookmark("Audi cars", "https://new.example/audi", "Vehicles"),
            NewBookmark("Renamed cooking", "HTTPS://WWW.ALLRECIPES.COM/", "Food"),
            NewBookmark("New", "https://example.test/new", "Other"));
        _ = Capture(() => Invoke(service, "Import", imported, true));
        IList bookmarks = GetBookmarks(service);

        Assert.HasCount(14, bookmarks);
        AssertBookmark(Invoke(service, "GetBookmarkByName", "Audi cars")!, "Audi cars", "https://new.example/audi", "Vehicles");
        Assert.DoesNotContain(bookmark => (string)bookmark.GetType().GetProperty("Url")!.GetValue(bookmark)! == "https://audi.ca", bookmarks.Cast<object>());
        AssertBookmark(bookmarks.Cast<object>().Single(bookmark => (string)bookmark.GetType().GetProperty("Name")!.GetValue(bookmark)! == "Renamed cooking"), "Renamed cooking", "HTTPS://WWW.ALLRECIPES.COM/", "Food");
        AssertBookmark(bookmarks[^1]!, "New", "https://example.test/new", "Other");
    }

    /// <summary>Verifies the import batch merge empty input leaves existing bookmarks untouched scenario.</summary>
    [TestMethod]

    public void Import_BatchMerge_EmptyInputLeavesExistingBookmarksUntouched()
    {
        object service = NewService;
        _ = Capture(() => Invoke(service, "Import", CreateBookmarkList(), true));

        Assert.HasCount(13, GetBookmarks(service));
    }

    /// <summary>Verifies the initial migration seeds sample data and changes persist across database contexts.</summary>
    [TestMethod]
    public void DatabaseMigration_PersistsBookmarksAcrossContexts()
    {
        string databasePath = Path.Combine(Path.GetTempPath(), $"Bookmarkr09-tests-{Guid.NewGuid():N}.db");
        DbContextOptions<BookmarkDbContext> options = new DbContextOptionsBuilder<BookmarkDbContext>()
            .UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = databasePath, Pooling = false }.ToString())
            .Options;

        try
        {
            using (BookmarkDbContext dbContext = new(options))
            {
                dbContext.Database.Migrate();
                object service = new Bookmarkr09.Services.BookmarkService.BookmarkService(dbContext);

                Assert.HasCount(13, GetBookmarks(service));
                _ = Invoke(service, "AddLink", "Persistent", "https://example.test/persistent", "Tests", false);
            }

            using (BookmarkDbContext dbContext = new(options))
            {
                object service = new Bookmarkr09.Services.BookmarkService.BookmarkService(dbContext);

                AssertBookmark(Invoke(service, "GetBookmarkByName", "Persistent")!, "Persistent", "https://example.test/persistent", "Tests");
                Assert.HasCount(14, GetBookmarks(service));
            }
        }
        finally
        {
            File.Delete(databasePath);
        }
    }

    /// <summary>Creates a bookmark service backed by an isolated in-memory SQLite database.</summary>
    private static object NewService
    {
        get
        {
            DbContextOptions<BookmarkDbContext> options = new DbContextOptionsBuilder<BookmarkDbContext>()
                .UseSqlite("Data Source=:memory:")
                .Options;
            BookmarkDbContext dbContext = new(options);
            dbContext.Database.OpenConnection();
            _ = dbContext.Database.EnsureCreated();
            dbContext.Bookmarks.AddRange(
            [
                new Bookmark("Packt Publishing", "https://packtpub.com/", "Tech Books"),
            new Bookmark("Audi cars", "https://audi.ca", "Cars"),
            new Bookmark("O'Reilly Media", "https://www.oreilly.com/", "Tech Books"),
            new Bookmark("Tesla", "https://www.tesla.com/", "Cars"),
            new Bookmark("Allrecipes", "https://www.allrecipes.com/", "Cooking"),
            new Bookmark("Twitter", "https://twitter.com/", "Social Media"),
            new Bookmark("Manning Publications", "https://www.manning.com/", "Tech Books"),
            new Bookmark("BMW", "https://www.bmw.com/", "Cars"),
            new Bookmark("Food Network", "https://www.foodnetwork.com/", "Cooking"),
            new Bookmark("Facebook", "https://www.facebook.com/", "Social Media"),
            new Bookmark("APress", "https://apress.com/", "Tech Books"),
            new Bookmark("LinkedIn", "https://www.linkedin.com/", "Social Media"),
            new Bookmark("Mercedes-Benz", "https://www.mercedes-benz.com/", "Cars")
            ]);
            _ = dbContext.SaveChanges();

            return new Bookmarkr09.Services.BookmarkService.BookmarkService(dbContext);
        }
    }

    /// <summary>Gets the bookmark collection from a service instance.</summary>
    /// <param name="service">The service to query.</param>
    /// <returns>The service's bookmarks.</returns>
    private static IList GetBookmarks(object service) => (IList)Invoke(service, "GetBookmarks")!;

    /// <summary>Gets the category collection from a service instance.</summary>
    /// <param name="service">The service to query.</param>
    /// <returns>The service's categories.</returns>
    private static IList GetCategories(object service) => (IList)Invoke(service, "GetCategories")!;

    /// <summary>Creates a bookmark model instance for a test.</summary>
    /// <param name="name">The bookmark name.</param>
    /// <param name="url">The bookmark URL.</param>
    /// <param name="category">The bookmark category.</param>
    /// <returns>The created bookmark.</returns>
    private static object NewBookmark(string name, string url, string category) => Activator.CreateInstance(BookmarkType, name, url, category)!;

    /// <summary>Creates a list of bookmark model instances for a test.</summary>
    /// <param name="bookmarks">The bookmark instances to include.</param>
    /// <returns>A list containing the supplied bookmarks.</returns>
    private static IList CreateBookmarkList(params object[] bookmarks)
    {
        IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(BookmarkType))!;
        foreach (object bookmark in bookmarks)
        {
            _ = list.Add(bookmark);
        }
        return list;
    }

    /// <summary>Invokes a service method by name for tests that load the application through reflection.</summary>
    /// <param name="service">The service instance.</param>
    /// <param name="methodName">The method to invoke.</param>
    /// <param name="arguments">The arguments supplied to the method.</param>
    /// <returns>The invoked method's result, if any.</returns>
    private static object? Invoke(object service, string methodName, params object?[] arguments)
    {
        MethodInfo method = ServiceType.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Single(candidate => candidate.Name == methodName && candidate.GetParameters().Length == arguments.Length);
        return method.Invoke(service, arguments);
    }

    /// <summary>Asserts that a bookmark has the expected name, URL, and category.</summary>
    /// <param name="bookmark">The bookmark to inspect.</param>
    /// <param name="name">The expected name.</param>
    /// <param name="url">The expected URL.</param>
    /// <param name="category">The expected category.</param>
    private static void AssertBookmark(object bookmark, string? name, string? url, string? category)
    {
        Type type = bookmark.GetType();
        Assert.AreEqual(name, type.GetProperty("Name")!.GetValue(bookmark));
        Assert.AreEqual(url, type.GetProperty("Url")!.GetValue(bookmark));
        Assert.AreEqual(category, type.GetProperty("Category")!.GetValue(bookmark));
    }

    /// <summary>Captures console output while an action runs.</summary>
    /// <param name="action">The action whose output to capture.</param>
    /// <returns>The captured console output.</returns>
    private static string Capture(Action action)
    {
        TextWriter original = Console.Out;
        IAnsiConsole originalAnsiConsole = AnsiConsole.Console;
        using StringWriter output = new();
        try
        {
            Console.SetOut(output);
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Out = new AnsiConsoleOutput(output),
                Ansi = AnsiSupport.No
            });
            action();
            return output.ToString();
        }
        finally
        {
            AnsiConsole.Console = originalAnsiConsole;
            Console.SetOut(original);
        }
    }

    /// <summary>Counts non-overlapping occurrences of a substring.</summary>
    /// <param name="text">The text to search.</param>
    /// <param name="value">The substring to count.</param>
    /// <returns>The number of matches.</returns>
    private static int CountOccurrences(string text, string value)
    {
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }
        return count;
    }
}
