using Spectre.Console;
using System.Collections;
using System.Reflection;

namespace Bookmarkr.Tests;

[TestClass]
[DoNotParallelize]
public sealed class BookmarkServiceTests
{
    private static readonly Assembly Application = Assembly.Load("Bookmarkr");
    private static readonly Type ServiceType = Application.GetType("Bookmarkr.Services.BookmarkService.BookmarkService", throwOnError: true)!;
    private static readonly Type BookmarkType = Application.GetType("Bookmarkr.Bookmark", throwOnError: true)!;
    private static readonly string NewLine = Environment.NewLine;
    private static readonly string[] expected = ["Tech Books", "Cars", "Cooking", "Social Media"];
    private static readonly string[] expectedArray = ["Tech Books", "Cars", "Cooking", "Social Media"];

    [TestMethod]
    public void Constructor_SeedsDefaultBookmarksAndCategories()
    {
        object service = NewService();
        IList bookmarks = GetBookmarks(service);

        Assert.HasCount(13, bookmarks);
        AssertBookmark(bookmarks[0]!, "Packt Publishing", "https://packtpub.com/", "Tech Books");
        Assert.AreSequenceEqual(expected, [.. GetCategories(service).Cast<string>()]);
    }

    [TestMethod]
    public void AddLink_AddsBookmarkAndHonorsSuccessFlag()
    {
        object service = NewService();
        string output = Capture(() => Invoke(service, "AddLink", "Docs", "https://example.test/docs", "Work", false));

        Assert.AreEqual(string.Empty, output);
        AssertBookmark(GetBookmarks(service)[^1]!, "Docs", "https://example.test/docs", "Work");
    }

    [TestMethod]
    public void AddLink_DuplicateNameIgnoringCase_LeavesExistingBookmarkUnchanged()
    {
        object service = NewService();
        string output = Capture(() => Invoke(service, "AddLink", "packt publishing", "https://example.test/other", "Other", false));

        Assert.Contains("already exists", output);
        Assert.HasCount(13, GetBookmarks(service));
        AssertBookmark(GetBookmarks(service)[0]!, "Packt Publishing", "https://packtpub.com/", "Tech Books");
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankNameIsAcceptedByDirectServiceCall(string? name)
    {
        object service = NewService();

        _ = Invoke(service, "AddLink", name, "https://example.test/new", "Work", false);

        AssertBookmark(GetBookmarks(service)[^1]!, name, "https://example.test/new", "Work");
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankUrlIsAcceptedByDirectServiceCall(string? url)
    {
        object service = NewService();

        _ = Invoke(service, "AddLink", "New", url, "Work", false);

        AssertBookmark(GetBookmarks(service)[^1]!, "New", url, "Work");
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void RemoveLink_BlankName_ReportsErrorAndPreservesState(string? name)
    {
        object service = NewService();
        string output = Capture(() => Invoke(service, "RemoveLink", name, false));

        Assert.Contains("name", output);
        Assert.HasCount(13, GetBookmarks(service));
    }

    [TestMethod]
    public void RemoveLink_MissingName_ReportsWarningAndPreservesState()
    {
        object service = NewService();
        string output = Capture(() => Invoke(service, "RemoveLink", "missing", false));

        Assert.Contains("No link with the name 'missing' exists", output);
        Assert.HasCount(13, GetBookmarks(service));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void RemoveLink_ExistingNameIgnoringCase_RemovesOnlyMatchAndHonorsMessage(bool showSuccess)
    {
        object service = NewService();
        string output = Capture(() => Invoke(service, "RemoveLink", "PACKT PUBLISHING", showSuccess));

        Assert.AreEqual(showSuccess, output.Contains("Bookmark successfully removed!", StringComparison.Ordinal));
        Assert.IsNull(Invoke(service, "GetBookmarkByName", "Packt Publishing"));
        Assert.HasCount(12, GetBookmarks(service));
    }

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
        object service = NewService();
        string output = Capture(() => Invoke(service, "UpdateLink", name, url, category));

        Assert.Contains(expectedMessage, output);
        AssertBookmark(GetBookmarks(service)[0]!, "Packt Publishing", "https://packtpub.com/", "Tech Books");
        Assert.HasCount(13, GetBookmarks(service));
    }

    [TestMethod]
    public void UpdateLink_MatchesNameIgnoringCase_ReplacesUrlAndPreservesNullCategory()
    {
        object service = NewService();
        _ = Capture(() => Invoke(service, "UpdateLink", "PACKT PUBLISHING", "new-url", null));
        IList bookmarks = GetBookmarks(service);

        Assert.HasCount(13, bookmarks);
        AssertBookmark(bookmarks[^1]!, "PACKT PUBLISHING", "new-url", "Tech Books");
        AssertBookmark(Invoke(service, "GetBookmarkByName", "Packt Publishing")!, "PACKT PUBLISHING", "new-url", "Tech Books");
    }

    [TestMethod]
    public void UpdateLink_NonNullCategory_ReplacesExistingCategory()
    {
        object service = NewService();
        _ = Capture(() => Invoke(service, "UpdateLink", "Packt Publishing", "new-url", "Reading"));

        AssertBookmark(GetBookmarks(service)[^1]!, "Packt Publishing", "new-url", "Reading");
    }

    [TestMethod]
    public void ListLinks_EmptyService_ReportsWarning()
    {
        object service = NewService();
        _ = Invoke(service, "Import", CreateBookmarkList(), false);
        string output = Capture(() => Invoke(service, "ListLinks"));

        Assert.Contains("No bookmarks have been added yet.", output);
    }

    [TestMethod]
    public void ListLinks_PrintsEveryFieldInInsertionOrder()
    {
        object service = NewService();
        string output = Capture(() => Invoke(service, "ListLinks"));

        Assert.Contains("Name: Packt Publishing | URL: https://packtpub.com/ | Category: Tech Books", output);
        Assert.IsLessThan(output.IndexOf("Name: Audi cars", StringComparison.Ordinal), output.IndexOf("Name: Packt Publishing", StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetBookmarkByName_IsCaseInsensitiveAndReturnsNullForMissing()
    {
        object service = NewService();
        object found = Invoke(service, "GetBookmarkByName", "pAcKt PuBlIsHiNg")!;

        AssertBookmark(found, "Packt Publishing", "https://packtpub.com/", "Tech Books");
        Assert.IsNull(Invoke(service, "GetBookmarkByName", "absent"));
    }

    [TestMethod]
    public void GetBookmarksByCategory_IsCaseInsensitiveAndReturnsOnlyMatches()
    {
        object service = NewService();
        IList matches = (IList)Invoke(service, "GetBookmarksByCategory", "cOoKiNg")!;

        Assert.HasCount(2, matches);
        Assert.IsTrue(matches.Cast<object>().All(item => (string)item.GetType().GetProperty("Category")!.GetValue(item)! == "Cooking"));
    }

    [TestMethod]
    public void GetCategories_EmptyCollectionReturnsEmptyList()
    {
        object service = NewService();
        _ = Invoke(service, "Import", CreateBookmarkList(), false);

        Assert.IsEmpty(GetCategories(service));
    }

    [TestMethod]
    public void GetCategories_ReturnsDistinctCategoriesInFirstSeenOrder()
    {
        object service = NewService();
        Assert.AreSequenceEqual(expectedArray, [.. GetCategories(service).Cast<string>()]);
    }

    [TestMethod]
    public void Import_SameUrlUnderNewName_ReplacesOldBookmarkAndReturnsConflict()
    {
        object service = NewService();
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

    [TestMethod]
    public void Import_NewUrl_AppendsAndReturnsNoConflict()
    {
        object service = NewService();

        Assert.IsNull(Invoke(service, "Import", NewBookmark("New", "https://example.test/new", "Reading")));
        AssertBookmark(GetBookmarks(service)[^1]!, "New", "https://example.test/new", "Reading");
    }

    [TestMethod]
    public void Import_SameNameAndUrl_AppendsWithoutConflict()
    {
        object service = NewService();
        object imported = NewBookmark("Packt Publishing", "https://packtpub.com/", "Reading");

        Assert.IsNull(Invoke(service, "Import", imported));
        Assert.HasCount(14, GetBookmarks(service));
        AssertBookmark(GetBookmarks(service)[^1]!, "Packt Publishing", "https://packtpub.com/", "Reading");
    }

    [TestMethod]
    public void Import_BatchWithoutMerge_ReplacesCollectionAndSkipsInvalidBookmarks()
    {
        object service = NewService();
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
        Assert.AreEqual(4, CountOccurrences(output, "bookmarks successfully added!"));
        Assert.Contains("is invalid and will be skipped", output);
    }

    [TestMethod]
    public void Import_BatchMerge_ReplacesExistingNameOrUrlIgnoringCaseAndKeepsUnmatched()
    {
        object service = NewService();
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

    [TestMethod]
    public void Import_BatchMerge_EmptyInputLeavesExistingBookmarksUntouched()
    {
        object service = NewService();
        _ = Capture(() => Invoke(service, "Import", CreateBookmarkList(), true));

        Assert.HasCount(13, GetBookmarks(service));
    }

    private static object NewService() => Activator.CreateInstance(ServiceType, nonPublic: true)!;

    private static IList GetBookmarks(object service) => (IList)Invoke(service, "GetBookmarks")!;

    private static IList GetCategories(object service) => (IList)Invoke(service, "GetCategories")!;

    private static object NewBookmark(string name, string url, string category) => Activator.CreateInstance(BookmarkType, name, url, category)!;

    private static IList CreateBookmarkList(params object[] bookmarks)
    {
        IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(BookmarkType))!;
        foreach (object bookmark in bookmarks)
        {
            _ = list.Add(bookmark);
        }
        return list;
    }

    private static object? Invoke(object service, string methodName, params object?[] arguments)
    {
        MethodInfo method = ServiceType.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Single(candidate => candidate.Name == methodName && candidate.GetParameters().Length == arguments.Length);
        return method.Invoke(service, arguments);
    }

    private static void AssertBookmark(object bookmark, string? name, string? url, string? category)
    {
        Type type = bookmark.GetType();
        Assert.AreEqual(name, type.GetProperty("Name")!.GetValue(bookmark));
        Assert.AreEqual(url, type.GetProperty("Url")!.GetValue(bookmark));
        Assert.AreEqual(category, type.GetProperty("Category")!.GetValue(bookmark));
    }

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
