using System.Collections;
using System.Reflection;

namespace Bookmarkr.Tests;

[TestClass]
[DoNotParallelize]
public sealed class BookmarkServiceTests
{
    private static readonly Type ServiceType = Assembly.Load("Bookmarkr").GetType("BookMarkr.BookmarkService", throwOnError: true)!;
    private static readonly string NewLine = Environment.NewLine;
    private const string Original = "[{\"Name\":\"Docs\",\"Url\":\"https://example.test/original\",\"Category\":\"Work\"}]";

    /// <summary>Verifies a new service starts empty even when a bookmark file exists.</summary>
    [TestMethod]
    public void NewService_StartsEmptyRegardlessOfBookmarkFile()
    {
        InTemporaryDirectory(static () =>
        {
            File.WriteAllText("bookmarkr.dat", Original);
            object service = NewService();

            IList bookmarks = (IList)Invoke(service, "GetBookmarks")!;

            Assert.IsEmpty(bookmarks);
        });
    }

    /// <summary>Verifies import replaces the service state while preserving imported order.</summary>
    [TestMethod]
    public void Import_ReplacesCurrentBookmarksInOrder()
    {
        object service = NewService();
        _ = Invoke(service, "AddLink", "Existing", "https://example.test/existing", "Work", false);
        Type bookmarkType = Assembly.Load("Bookmarkr").GetType("BookMarkr.Bookmark", throwOnError: true)!;
        Type bookmarkListType = typeof(List<>).MakeGenericType(bookmarkType);
        IList imported = (IList)Activator.CreateInstance(bookmarkListType)!;
        _ = imported.Add(Activator.CreateInstance(bookmarkType, "Docs", "https://example.test/docs", "Work")!);
        _ = imported.Add(Activator.CreateInstance(bookmarkType, "Other", "https://example.test/other", "Personal")!);

        _ = Invoke(service, "Import", imported, false);

        IList bookmarks = (IList)Invoke(service, "GetBookmarks")!;
        Assert.HasCount(2, bookmarks);
        AssertBookmark(bookmarks[0]!, "Docs", "https://example.test/docs", "Work");
        AssertBookmark(bookmarks[1]!, "Other", "https://example.test/other", "Personal");
    }

    /// <summary>Verifies merge preserves unmatched bookmarks and replaces matches by name or URL.</summary>
    [TestMethod]
    public void Import_MergePreservesAndReplacesMatchingBookmarks()
    {
        object service = NewService();
        Type bookmarkType = Assembly.Load("Bookmarkr").GetType("BookMarkr.Bookmark", throwOnError: true)!;
        Type bookmarkListType = typeof(List<>).MakeGenericType(bookmarkType);

        IList existing = (IList)Activator.CreateInstance(bookmarkListType)!;
        _ = existing.Add(Activator.CreateInstance(bookmarkType, "Docs", "https://example.test/docs-old", "Work")!);
        _ = existing.Add(Activator.CreateInstance(bookmarkType, "Other", "https://example.test/other", "Personal")!);
        _ = existing.Add(Activator.CreateInstance(bookmarkType, "Keep", "https://example.test/keep", "Reading")!);
        _ = Invoke(service, "Import", existing, false);

        IList imported = (IList)Activator.CreateInstance(bookmarkListType)!;
        _ = imported.Add(Activator.CreateInstance(bookmarkType, "Docs", "https://example.test/docs-new", "New category")!);
        _ = imported.Add(Activator.CreateInstance(bookmarkType, "Renamed", "https://example.test/other", "Social")!);

        string output = Capture(() => Invoke(service, "Import", imported, true));

        IList bookmarks = (IList)Invoke(service, "GetBookmarks")!;
        Assert.HasCount(3, bookmarks);
        AssertBookmark(bookmarks[0]!, "Keep", "https://example.test/keep", "Reading");
        AssertBookmark(bookmarks[1]!, "Docs", "https://example.test/docs-new", "New category");
        AssertBookmark(bookmarks[2]!, "Renamed", "https://example.test/other", "Social");
        Assert.AreEqual("1 bookmarks successfully merged!" + NewLine + "2 bookmarks successfully merged!" + NewLine, output);
    }

    /// <summary>Verifies the service accepts blank names when called directly.</summary>
    /// <param name="name">The blank bookmark name supplied to the service.</param>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankName_DirectServiceAddsValue(string? name)
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            string output = Capture(() => Invoke(service, "AddLink", name, "https://example.test/new", "New", true));
            Assert.AreEqual("Bookmark successfully added!" + NewLine + "2" + NewLine, output);
            AssertTwoBookmarks(service, name, "https://example.test/new", "New");
        });
    }

    /// <summary>Verifies the service accepts blank URLs when called directly.</summary>
    /// <param name="url">The blank bookmark URL supplied to the service.</param>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankUrl_DirectServiceAddsValue(string? url)
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            string output = Capture(() => Invoke(service, "AddLink", "New", url, "New", true));
            Assert.AreEqual("Bookmark successfully added!" + NewLine + "2" + NewLine, output);
            AssertTwoBookmarks(service, "New", url, "New");
        });
    }

    /// <summary>Verifies duplicate names are detected without regard to case.</summary>
    [TestMethod]
    public void AddLink_DuplicateNameIgnoringCase_ReportsWarningAndPreservesOriginal()
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            string output = Capture(() => Invoke(service, "AddLink", "dOcS", "https://example.test/new", "New", false));
            Assert.AreEqual("A link with the name 'dOcS' already exists. It will not be added" + NewLine + "To update the existing link, use the command: bookmarkr link update --name dOcS --url https://example.test/new" + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    /// <summary>Verifies valid bookmarks are added and success output follows the requested flag.</summary>
    /// <param name="showSuccess">Whether the service should display its success message.</param>
    /// <param name="message">The expected success message when enabled.</param>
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

    /// <summary>Verifies blank remove names report an error and leave state unchanged.</summary>
    /// <param name="name">The blank bookmark name supplied to the service.</param>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void RemoveLink_BlankName_ReportsErrorAndPreservesBookmarks(string? name)
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            string output = Capture(() => Invoke(service, "RemoveLink", name, false));
            Assert.AreEqual("The 'name' for the link is not provided." + NewLine + "To remove the existing link, use the command: bookmarkr link remove --name <name>" + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    /// <summary>Verifies a missing remove target still produces a warning.</summary>
    [TestMethod]
    public void RemoveLink_MissingName_ReportsWarningEvenWhenSuccessSuppressed()
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            string output = Capture(() => Invoke(service, "RemoveLink", "Missing", false));
            Assert.AreEqual("No link with the name 'Missing' exists. No link was removed." + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    /// <summary>Verifies case-insensitive removal deletes only the match and respects its success flag.</summary>
    /// <param name="showSuccess">Whether the service should display its success message.</param>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void RemoveLink_ExistingNameIgnoringCase_RemovesOnlyMatchAndHonorsSuccessFlag(bool showSuccess)
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            _ = Invoke(service, "AddLink", "Other", "other", "Personal", false);
            string output = Capture(() => Invoke(service, "RemoveLink", "dOcS", showSuccess));
            Assert.AreEqual(showSuccess ? "Bookmark successfully removed!" + NewLine : string.Empty, output);
            AssertSingleBookmark(service, "Other", "other", "Personal");
        });
    }

    /// <summary>Verifies blank update names report an error without changing the bookmark.</summary>
    /// <param name="name">The blank bookmark name supplied to the service.</param>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void UpdateLink_BlankName_ReportsErrorAndPreservesBookmark(string? name)
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            string output = Capture(() => Invoke(service, "UpdateLink", name, "new", "New"));
            Assert.AreEqual("The 'name' for the link is not provided." + NewLine + "To update the existing link, use the command: bookmarkr link update --name <name> --url <url>" + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    /// <summary>Verifies blank update URLs report an error without changing the bookmark.</summary>
    /// <param name="url">The blank replacement URL supplied to the service.</param>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void UpdateLink_BlankUrl_ReportsErrorAndPreservesBookmark(string? url)
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            string output = Capture(() => Invoke(service, "UpdateLink", "Docs", url, "New"));
            Assert.AreEqual("The 'url' for the link is not provided." + NewLine + "To update the existing link, use the command: bookmarkr link update --name <name> --url <url>" + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    /// <summary>Verifies updates for unknown names report an error without changing state.</summary>
    [TestMethod]
    public void UpdateLink_MissingName_ReportsErrorAndPreservesBookmark()
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            string output = Capture(() => Invoke(service, "UpdateLink", "Missing", "new", "New"));
            Assert.AreEqual("The 'name' to be updated cannot be found." + NewLine + "You must use the 'add' command." + NewLine, output);
            AssertSingleBookmark(service, "Docs", "https://example.test/original", "Work");
        });
    }

    /// <summary>Verifies updates find names case-insensitively and apply category behavior.</summary>
    /// <param name="category">The replacement category, or null to preserve the current category.</param>
    /// <param name="expectedCategory">The category expected after the update.</param>
    [TestMethod]
    [DataRow(null, "Work")]
    [DataRow("Personal", "Personal")]
    [DataRow("", "")]
    public void UpdateLink_ExistingNameIgnoringCase_UpdatesUrlAndCategory(string? category, string expectedCategory)
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            string output = Capture(() => Invoke(service, "UpdateLink", "dOcS", "new", category));
            Assert.AreEqual("Bookmark successfully updated!" + NewLine, output);
            AssertSingleBookmark(service, "dOcS", "new", expectedCategory);
        });
    }

    /// <summary>Verifies listing an empty service reports a warning.</summary>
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

    /// <summary>Verifies listing prints bookmark fields in insertion order.</summary>
    [TestMethod]
    public void ListLinks_Bookmarks_PrintsAllFieldsInInsertionOrder()
    {
        InTemporaryDirectory(() =>
        {
            object service = NewService();
            _ = Invoke(service, "AddLink", "Docs", "docs", "Work", false);
            _ = Invoke(service, "AddLink", "Other", "other", "Personal", false);
            string output = Capture(() => Invoke(service, "ListLinks"));
            Assert.AreEqual("Name: Docs | URL: docs | Category: Work" + NewLine + "Name: Other | URL: other | Category: Personal" + NewLine, output);
        });
    }

    /// <summary>Verifies bookmark record equality includes every stored field.</summary>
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

    /// <summary>Verifies error messages are written and the previous console color is restored.</summary>
    [TestMethod]
    public void Helper_ShowErrorMessage_WritesEveryLineAndRestoresColor()
    {
        AssertHelperWritesAndRestoresColor("ShowErrorMessage", new[] { "first error", "second error" }, ConsoleColor.Cyan);
    }

    /// <summary>Verifies warning messages are written and the previous console color is restored.</summary>
    [TestMethod]
    public void Helper_ShowWarningMessage_WritesEveryLineAndRestoresColor()
    {
        AssertHelperWritesAndRestoresColor("ShowWarningMessage", new[] { "first warning", "second warning" }, ConsoleColor.Magenta);
    }

    /// <summary>Verifies success messages are written and the previous console color is restored.</summary>
    [TestMethod]
    public void Helper_ShowSuccessMessage_WritesEveryLineAndRestoresColor()
    {
        AssertHelperWritesAndRestoresColor("ShowSuccessMessage", new[] { "first success", "second success" }, ConsoleColor.Blue);
    }

    /// <summary>Verifies updating a non-final bookmark moves it to the end and retains its category.</summary>
    [TestMethod]
    public void UpdateLink_NonLastBookmark_MovesUpdatedBookmarkToEndAndPreservesCategory()
    {
        InTemporaryDirectory(() =>
        {
            object service = NewServiceWithOriginal();
            _ = Invoke(service, "AddLink", "Other", "https://example.test/other", "Personal", false);
            string output = Capture(() => Invoke(service, "UpdateLink", "dOcS", "updated path", null));

            Assert.AreEqual("Bookmark successfully updated!" + NewLine, output);
            IList bookmarks = (IList)Invoke(service, "GetBookmarks")!;
            Assert.HasCount(2, bookmarks);
            AssertBookmark(bookmarks[0]!, "Other", "https://example.test/other", "Personal");
            AssertBookmark(bookmarks[1]!, "dOcS", "updated path", "Work");
        });
    }

    /// <summary>Asserts that the original and newly added bookmarks have the expected values.</summary>
    /// <param name="service">The service whose bookmark collection is checked.</param>
    /// <param name="addedName">The expected name of the added bookmark.</param>
    /// <param name="addedUrl">The expected URL of the added bookmark.</param>
    /// <param name="addedCategory">The expected category of the added bookmark.</param>
    private static void AssertTwoBookmarks(object service, string? addedName, string? addedUrl, string addedCategory)
    {
        IList bookmarks = (IList)Invoke(service, "GetBookmarks")!;
        Assert.HasCount(2, bookmarks);
        AssertBookmark(bookmarks[0]!, "Docs", "https://example.test/original", "Work");
        AssertBookmark(bookmarks[1]!, addedName, addedUrl, addedCategory);
    }

    /// <summary>Checks helper output and verifies it restores a configurable console color.</summary>
    /// <param name="methodName">The helper method to invoke.</param>
    /// <param name="messages">The message lines expected in the output.</param>
    /// <param name="testColor">The console color to set before invoking the helper.</param>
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

    /// <summary>Determines whether the current console supports setting the specified color.</summary>
    /// <param name="color">The console color to try setting.</param>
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

    /// <summary>Creates a BookmarkService instance through its non-public constructor.</summary>
    private static object NewService() => Activator.CreateInstance(ServiceType, nonPublic: true)!;

    /// <summary>Creates a service preloaded with the original fixture bookmark.</summary>
    private static object NewServiceWithOriginal()
    {
        object service = NewService();
        Type bookmarkType = Assembly.Load("Bookmarkr").GetType("BookMarkr.Bookmark", throwOnError: true)!;
        Type bookmarkListType = typeof(List<>).MakeGenericType(bookmarkType);
        IList bookmarks = (IList)Activator.CreateInstance(bookmarkListType)!;
        _ = bookmarks.Add(Activator.CreateInstance(bookmarkType, "Docs", "https://example.test/original", "Work")!);
        _ = Invoke(service, "Import", bookmarks, false);
        return service;
    }

    /// <summary>Invokes a non-public service method for focused unit testing.</summary>
    /// <param name="service">The service instance, or null when invoking a static method.</param>
    /// <param name="method">The name of the method to invoke.</param>
    /// <param name="arguments">The arguments passed to the method.</param>
    private static object? Invoke(object? service, string method, params object?[] arguments)
    {
        BindingFlags flags = BindingFlags.NonPublic | (service is null ? BindingFlags.Static : BindingFlags.Instance);
        return ServiceType.GetMethod(method, flags)!.Invoke(service, arguments);
    }

    /// <summary>Asserts that the service contains exactly the expected bookmark.</summary>
    /// <param name="service">The service whose bookmark collection is checked.</param>
    /// <param name="name">The expected bookmark name.</param>
    /// <param name="url">The expected bookmark URL.</param>
    /// <param name="category">The expected bookmark category.</param>
    private static void AssertSingleBookmark(object service, string name, string url, string category)
    {
        IList bookmarks = (IList)Invoke(service, "GetBookmarks")!;
        Assert.HasCount(1, bookmarks);
        AssertBookmark(bookmarks[0]!, name, url, category);
    }

    /// <summary>Asserts the name, URL, and category properties of a bookmark.</summary>
    /// <param name="bookmark">The bookmark object to inspect.</param>
    /// <param name="name">The expected bookmark name.</param>
    /// <param name="url">The expected bookmark URL.</param>
    /// <param name="category">The expected bookmark category.</param>
    private static void AssertBookmark(object bookmark, string? name, string? url, string? category)
    {
        Type type = bookmark.GetType();
        Assert.AreEqual(name, type.GetProperty("Name")!.GetValue(bookmark));
        Assert.AreEqual(url, type.GetProperty("Url")!.GetValue(bookmark));
        Assert.AreEqual(category, type.GetProperty("Category")!.GetValue(bookmark));
    }

    /// <summary>Captures standard output produced while the action runs.</summary>
    /// <param name="action">The action whose standard output should be captured.</param>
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

    /// <summary>Runs a test in an isolated current working directory.</summary>
    /// <param name="action">The test action to execute in the temporary directory.</param>
    private static void InTemporaryDirectory(Action action)
    {
        string original = Directory.GetCurrentDirectory();
        string temporary = Path.Combine(Path.GetTempPath(), "BookmarkServiceTests-" + Guid.NewGuid());
        _ = Directory.CreateDirectory(temporary);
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
    /// <summary>Verifies record equality detects changes to a bookmark name or category.</summary>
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
