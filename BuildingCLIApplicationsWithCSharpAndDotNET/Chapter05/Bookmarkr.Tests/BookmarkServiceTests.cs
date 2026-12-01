using System.Collections;
using System.Reflection;
using System.Text.Json;

namespace BookMarkr.Tests;

[TestClass]
[DoNotParallelize]
public sealed class BookmarkServiceTests
{
    private static readonly Type ServiceType = Assembly.Load("Bookmarkr").GetType("BookMarkr.BookmarkService", throwOnError: true)!;
    private static readonly string NewLine = Environment.NewLine;
    private const string Original = "[{\"Name\":\"Docs\",\"Url\":\"https://example.test/original\",\"Category\":\"Work\"}]";

    [TestMethod]
    public void ReadBookmarks_MissingFile_ReturnsEmptyList()
    {
        InTemporaryDirectory(static () =>
        {
            IList bookmarks = (IList)Invoke(null, "ReadBookmarks")!;
            Assert.IsEmpty(bookmarks);
        });
    }

    [TestMethod]
    public void ReadBookmarks_ExistingFile_ReturnsBookmarksInOrder()
    {
        InTemporaryDirectory(static () =>
        {
            File.WriteAllText("bookmarkr.dat", "[{\"Name\":\"Docs\",\"Url\":\"https://example.test/docs\",\"Category\":\"Work\"},{\"Name\":\"Other\",\"Url\":\"https://example.test/other\",\"Category\":\"Personal\"}]");
            IList bookmarks = (IList)Invoke(null, "ReadBookmarks")!;
            Assert.HasCount(2, bookmarks);
            AssertBookmark(bookmarks[0]!, "Docs", "https://example.test/docs", "Work");
            AssertBookmark(bookmarks[1]!, "Other", "https://example.test/other", "Personal");
        });
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("null")]
    [DataRow("{}")]
    public void ReadBookmarks_InvalidContents_ThrowsJsonException(string contents)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", contents);
            TargetInvocationException error = Assert.ThrowsExactly<TargetInvocationException>(() => Invoke(null, "ReadBookmarks"));
            Assert.IsInstanceOfType<JsonException>(error.InnerException);
        });
    }

    [TestMethod]
    public void WriteBookmarks_ReplacesFileAndRoundTripsCurrentState()
    {
        InTemporaryDirectory(static () =>
        {
            object service = NewService();
            Invoke(service, "AddLink", "Docs", "https://example.test/a?x=1&y=2", "Work", false);
            Invoke(service, "AddLink", "Other", "https://example.test/other", "Personal", false);
            File.WriteAllText("bookmarkr.dat", "old content");

            Invoke(service, "WriteBookmarks");

            IList bookmarks = (IList)Invoke(null, "ReadBookmarks")!;
            Assert.HasCount(2, bookmarks);
            AssertBookmark(bookmarks[0]!, "Docs", "https://example.test/a?x=1&y=2", "Work");
            AssertBookmark(bookmarks[1]!, "Other", "https://example.test/other", "Personal");
        });
    }

    [TestMethod]
    public void WriteBookmarks_EmptyService_ReplacesFileWithEmptyList()
    {
        InTemporaryDirectory(static () =>
        {
            object service = NewService();
            File.WriteAllText("bookmarkr.dat", Original);
            Invoke(service, "WriteBookmarks");
            Assert.AreEqual("[]", File.ReadAllText("bookmarkr.dat"));
        });
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankName_DirectServiceAddsValue(string? name)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            string output = Capture(() => Invoke(service, "AddLink", name, "https://example.test/new", "New", true));
            Assert.AreEqual("Bookmark successfully added!" + NewLine + "2" + NewLine, output);
            AssertTwoBookmarks(service, name, "https://example.test/new", "New");
        });
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankUrl_DirectServiceAddsValue(string? url)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            string output = Capture(() => Invoke(service, "AddLink", "New", url, "New", true));
            Assert.AreEqual("Bookmark successfully added!" + NewLine + "2" + NewLine, output);
            AssertTwoBookmarks(service, "New", url, "New");
        });
    }

    [TestMethod]
    public void AddLink_DuplicateNameIgnoringCase_ReportsWarningAndPreservesOriginal()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            string output = Capture(() => Invoke(service, "AddLink", "dOcS", "https://example.test/new", "New", false));
            Assert.AreEqual("A link with the name 'dOcS' already exists. It will not be added" + NewLine + "To update the existing link, use the command: bookmarkr link update --name dOcS --url https://example.test/new" + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    [TestMethod]
    [DataRow(true, "Bookmark successfully added!")]
    [DataRow(false, "")]
    public void AddLink_ValidBookmark_AddsValuesAndHonorsSuccessFlag(bool showSuccess, string message)
    {
        InTemporaryDirectory(() =>
        {
            object service = NewService();
            string output = Capture(() => Invoke(service, "AddLink", "Docs", "not a URL", "Work", showSuccess));
            Assert.AreEqual(showSuccess ? message + NewLine + "1" + NewLine : message, output);
            AssertSingleBookmark(service, "Docs", "not a URL", "Work");
        });
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void RemoveLink_BlankName_ReportsErrorAndPreservesBookmarks(string? name)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            string output = Capture(() => Invoke(service, "RemoveLink", name, false));
            Assert.AreEqual("The 'name' for the link is not provided." + NewLine + "To remove the existing link, use the command: bookmarkr link remove --name <name>" + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    [TestMethod]
    public void RemoveLink_MissingName_ReportsWarningEvenWhenSuccessSuppressed()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            string output = Capture(() => Invoke(service, "RemoveLink", "Missing", false));
            Assert.AreEqual("No link with the name 'Missing' exists. No link was removed." + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void RemoveLink_ExistingNameIgnoringCase_RemovesOnlyMatchAndHonorsSuccessFlag(bool showSuccess)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            Invoke(service, "AddLink", "Other", "other", "Personal", false);
            string output = Capture(() => Invoke(service, "RemoveLink", "dOcS", showSuccess));
            Assert.AreEqual(showSuccess ? "Bookmark successfully removed!" + NewLine : string.Empty, output);
            AssertSingleBookmark(service, "Other", "other", "Personal");
        });
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void UpdateLink_BlankName_ReportsErrorAndPreservesBookmark(string? name)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            string output = Capture(() => Invoke(service, "UpdateLink", name, "new", "New"));
            Assert.AreEqual("The 'name' for the link is not provided." + NewLine + "To update the existing link, use the command: bookmarkr link update --name <name> --url <url>" + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void UpdateLink_BlankUrl_ReportsErrorAndPreservesBookmark(string? url)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            string output = Capture(() => Invoke(service, "UpdateLink", "Docs", url, "New"));
            Assert.AreEqual("The 'url' for the link is not provided." + NewLine + "To update the existing link, use the command: bookmarkr link update --name <name> --url <url>" + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    [TestMethod]
    public void UpdateLink_MissingName_ReportsErrorAndPreservesBookmark()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            string output = Capture(() => Invoke(service, "UpdateLink", "Missing", "new", "New"));
            Assert.AreEqual("The 'name' to be updated cannot be found." + NewLine + "You must use the 'add' command." + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    [TestMethod]
    [DataRow(null, "Work")]
    [DataRow("Personal", "Personal")]
    [DataRow("", "")]
    public void UpdateLink_ExistingNameIgnoringCase_UpdatesUrlAndCategory(string? category, string expectedCategory)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            string output = Capture(() => Invoke(service, "UpdateLink", "dOcS", "new", category));
            Assert.AreEqual("Bookmark successfully updated!" + NewLine, output);
            AssertSingleBookmark(service, "dOcS", "new", expectedCategory);
        });
    }

    [TestMethod]
    public void ListLinks_EmptyService_ReportsWarning()
    {
        InTemporaryDirectory(() =>
        {
            object service = NewService();
            string output = Capture(() => Invoke(service, "ListLinks"));
            Assert.AreEqual("No bookmarks have been added yet." + NewLine, output);
        });
    }

    [TestMethod]
    public void ListLinks_Bookmarks_PrintsAllFieldsInInsertionOrder()
    {
        InTemporaryDirectory(() =>
        {
            object service = NewService();
            Invoke(service, "AddLink", "Docs", "docs", "Work", false);
            Invoke(service, "AddLink", "Other", "other", "Personal", false);
            string output = Capture(() => Invoke(service, "ListLinks"));
            Assert.AreEqual("Name: Docs | URL: docs | Category: Work" + NewLine + "Name: Other | URL: other | Category: Personal" + NewLine, output);
        });
    }

    [TestMethod]
    public void Bookmark_RecordEquality_UsesAllPersistedFields()
    {
        Type bookmarkType = Assembly.Load("Bookmarkr").GetType("BookMarkr.Bookmark", throwOnError: true)!;
        object first = Activator.CreateInstance(bookmarkType, new object?[] { "Docs", "https://example.test/docs", "Read later" })!;
        object sameValues = Activator.CreateInstance(bookmarkType, new object?[] { "Docs", "https://example.test/docs", "Read later" })!;
        object changedUrl = Activator.CreateInstance(bookmarkType, new object?[] { "Docs", "https://example.test/other", "Read later" })!;

        Assert.AreEqual(first, sameValues);
        Assert.AreNotEqual(first, changedUrl);
        AssertBookmark(first, "Docs", "https://example.test/docs", "Read later");
    }

    [TestMethod]
    public void Helper_ShowErrorMessage_WritesEveryLineAndRestoresColor()
    {
        AssertHelperWritesAndRestoresColor("ShowErrorMessage", new[] { "first error", "second error" }, ConsoleColor.Cyan);
    }

    [TestMethod]
    public void Helper_ShowWarningMessage_WritesEveryLineAndRestoresColor()
    {
        AssertHelperWritesAndRestoresColor("ShowWarningMessage", new[] { "first warning", "second warning" }, ConsoleColor.Magenta);
    }

    [TestMethod]
    public void Helper_ShowSuccessMessage_WritesEveryLineAndRestoresColor()
    {
        AssertHelperWritesAndRestoresColor("ShowSuccessMessage", new[] { "first success", "second success" }, ConsoleColor.Blue);
    }

    [TestMethod]
    public void UpdateLink_NonLastBookmark_MovesUpdatedBookmarkToEndAndPersistsCategory()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();
            Invoke(service, "AddLink", "Other", "https://example.test/other", "Personal", false);
            string output = Capture(() => Invoke(service, "UpdateLink", "dOcS", "updated path", null));

            Assert.AreEqual("Bookmark successfully updated!" + NewLine, output);
            Invoke(service, "WriteBookmarks");
            IList bookmarks = (IList)Invoke(null, "ReadBookmarks")!;
            Assert.HasCount(2, bookmarks);
            AssertBookmark(bookmarks[0]!, "Other", "https://example.test/other", "Personal");
            AssertBookmark(bookmarks[1]!, "dOcS", "updated path", "Work");
        });
    }

    private static void AssertTwoBookmarks(object service, string? addedName, string? addedUrl, string addedCategory)
    {
        Invoke(service, "WriteBookmarks");
        IList bookmarks = (IList)Invoke(null, "ReadBookmarks")!;
        Assert.HasCount(2, bookmarks);
        AssertBookmark(bookmarks[0]!, "Docs", "https://example.test/original", "Work");
        AssertBookmark(bookmarks[1]!, addedName, addedUrl, addedCategory);
    }

    private static void AssertHelperWritesAndRestoresColor(string methodName, string[] messages, ConsoleColor testColor)
    {
        Type helperType = Assembly.Load("Bookmarkr").GetType("Helper", throwOnError: true)!;
        ConsoleColor originalColor = Console.ForegroundColor;
        bool colorCanBeSet = CanSetConsoleColor(testColor);
        try
        {
            if (colorCanBeSet)
            {
                Console.ForegroundColor = testColor;
            }
            string output = Capture(() => helperType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static)!.Invoke(null, new object?[] { messages }));
            Assert.AreEqual(string.Join(NewLine, messages) + NewLine, output);
            if (colorCanBeSet)
            {
                Assert.AreEqual(testColor, Console.ForegroundColor);
            }
        }
        finally
        {
            Console.ForegroundColor = originalColor;
        }
    }

    private static bool CanSetConsoleColor(ConsoleColor color)
    {
        ConsoleColor originalColor = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = color;
            return Console.ForegroundColor == color;
        }
        finally
        {
            Console.ForegroundColor = originalColor;
        }
    }

    private static object NewService() => Activator.CreateInstance(ServiceType, nonPublic: true)!;

    private static object? Invoke(object? service, string method, params object?[] arguments)
    {
        BindingFlags flags = BindingFlags.NonPublic | (service is null ? BindingFlags.Static : BindingFlags.Instance);
        return ServiceType.GetMethod(method, flags)!.Invoke(service, arguments);
    }

    private static void AssertSingleBookmark(object service, string name, string url, string category)
    {
        Invoke(service, "WriteBookmarks");
        IList bookmarks = (IList)Invoke(null, "ReadBookmarks")!;
        Assert.HasCount(1, bookmarks);
        AssertBookmark(bookmarks[0]!, name, url, category);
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
        using StringWriter output = new();
        try
        {
            Console.SetOut(output);
            action();
            return output.ToString();
        }
        finally
        {
            Console.SetOut(original);
        }
    }

    private static void InTemporaryDirectory(Action action)
    {
        string original = Directory.GetCurrentDirectory();
        string temporary = Path.Combine(Path.GetTempPath(), "BookmarkServiceTests-" + Guid.NewGuid());
        Directory.CreateDirectory(temporary);
        try
        {
            Directory.SetCurrentDirectory(temporary);
            action();
        }
        finally
        {
            Directory.SetCurrentDirectory(original);
            File.Delete(Path.Combine(temporary, "bookmarkr.dat"));
            Directory.Delete(temporary);
        }
    }
    [TestMethod]
    public void Bookmark_RecordEquality_DistinguishesNameAndCategory()
    {
        Type bookmarkType = Assembly.Load("Bookmarkr").GetType("BookMarkr.Bookmark", throwOnError: true)!;
        object original = Activator.CreateInstance(bookmarkType, new object?[] { "Docs", "https://example.test/docs", "Read later" })!;
        object sameValues = Activator.CreateInstance(bookmarkType, new object?[] { "Docs", "https://example.test/docs", "Read later" })!;
        object changedName = Activator.CreateInstance(bookmarkType, new object?[] { "Other", "https://example.test/docs", "Read later" })!;
        object changedCategory = Activator.CreateInstance(bookmarkType, new object?[] { "Docs", "https://example.test/docs", "Cooking" })!;

        Assert.AreEqual(original, sameValues);
        Assert.AreNotEqual(original, changedName);
        Assert.AreNotEqual(original, changedCategory);
        AssertBookmark(changedName, "Other", "https://example.test/docs", "Read later");
        AssertBookmark(changedCategory, "Docs", "https://example.test/docs", "Cooking");
    }

}
