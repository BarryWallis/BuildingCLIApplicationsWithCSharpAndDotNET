using System.Collections;
using System.Reflection;
using System.Text.Json;

namespace Bookmarkr06.Tests;

[TestClass]
[DoNotParallelize]
public sealed class CategoryUpdateTests
{
    private static readonly Assembly Application = Assembly.Load("Bookmarkr");
    private static readonly Type ServiceType = Application.GetType("Bookmarkr.BookmarkService", throwOnError: true)!;

    /// <summary>Verifies updates replace the URL and preserve or replace the category as requested.</summary>
    /// <param name="category">The replacement category, or null to preserve the current category.</param>
    /// <param name="expectedCategory">The category expected after the update.</param>
    [TestMethod]
    [DataRow(null, "Work")]
    [DataRow("Personal", "Personal")]
    [DataRow("No category", "No category")]
    public void UpdateLink_ChangesUrlAndPreservesOrReplacesCategory(string? category, string expectedCategory)
    {
        object service = NewServiceWithBookmark("Docs", "https://example.test/original", "Work");

        _ = CaptureOutput(() => Invoke(service, "UpdateLink", "Docs", "https://example.test/updated", category));

        IList bookmarks = (IList)Invoke(service, "GetBookmarks")!;
        Assert.HasCount(1, bookmarks);
        AssertBookmark(bookmarks[0]!, "Docs", "https://example.test/updated", expectedCategory);
    }

    /// <summary>Verifies each updated bookmark receives its corresponding replacement category.</summary>
    [TestMethod]
    public void UpdateLink_MultipleItems_PairsEachReplacementCategoryWithItsBookmark()
    {
        object service = NewServiceWithBookmarks(
            ("Docs", "https://example.test/docs", "Work"),
            ("Second", "https://example.test/second", "Cooking"));

        _ = CaptureOutput(() =>
        {
            _ = Invoke(service, "UpdateLink", "Docs", "https://example.test/updated-docs", "Read later");
            _ = Invoke(service, "UpdateLink", "Second", "https://example.test/updated-second", "Social media");
        });

        IList bookmarks = (IList)Invoke(service, "GetBookmarks")!;
        Assert.HasCount(2, bookmarks);
        AssertBookmark(FindBookmark(bookmarks, "Docs"), "Docs", "https://example.test/updated-docs", "Read later");
        AssertBookmark(FindBookmark(bookmarks, "Second"), "Second", "https://example.test/updated-second", "Social media");
    }

    /// <summary>Verifies the root command greets the user without creating a data file.</summary>
    [TestMethod]
    public void RootCommand_PrintsGreetingWithoutCreatingBookmarkStore()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution execution = CaptureCommand();

            Assert.AreEqual(0, execution.ExitCode);
            Assert.AreEqual("Hello from the root command!" + Environment.NewLine, execution.StandardOutput);
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies list reports an empty store when nothing has been imported.</summary>
    [TestMethod]
    public void LinkList_WithoutImportedBookmarks_ReportsEmptyStore()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution execution = CaptureCommand("link", "--list");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.AreEqual("No bookmarks have been added yet." + Environment.NewLine, execution.StandardOutput);
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies adding a bookmark does not automatically write the data file.</summary>
    [TestMethod]
    public void AddCommand_DoesNotAutomaticallyPersistToBookmarkFile()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution execution = CaptureCommand("link", "add", "--name", "Docs", "--url", "https://example.test/docs");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.Contains("Bookmark successfully added!", execution.StandardOutput);
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies export writes an empty bookmark collection as JSON and replaces existing output.</summary>
    /// <param name="fileOption">The long or short output-file option.</param>
    [TestMethod]
    [DataRow("--file")]
    [DataRow("-f")]
    public void ExportCommand_WritesCurrentBookmarksAsJson(string fileOption)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("export file with space.json", "stale export data");

            CommandExecution execution = CaptureCommand("export", fileOption, "export file with space.json");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.AreEqual(string.Empty, execution.StandardOutput);
            Assert.AreEqual(string.Empty, execution.StandardError);
            Assert.AreEqual("[]", File.ReadAllText("export file with space.json"));
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText("export file with space.json"));
            Assert.AreEqual(JsonValueKind.Array, document.RootElement.ValueKind);
            Assert.AreEqual(0, document.RootElement.GetArrayLength());
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies export requires an output file path.</summary>
    [TestMethod]
    public void ExportCommand_RequiresAnOutputFile()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution execution = CaptureCommand("export");

            Assert.AreNotEqual(0, execution.ExitCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(execution.StandardOutput + execution.StandardError));
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies export reports a missing parent directory instead of creating the destination.</summary>
    [TestMethod]
    public void ExportCommand_MissingOutputDirectory_ReportsPathError()
    {
        InTemporaryDirectory(() =>
        {
            string outputPath = Path.Combine("missing", "export.json");

            CommandExecution execution = CaptureCommand("export", "--file", outputPath);

            Assert.AreEqual(0, execution.ExitCode);
            Assert.Contains("cannot be found due to an invalid path", execution.StandardOutput + execution.StandardError);
            Assert.IsFalse(File.Exists(outputPath));
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies import accepts an existing JSON file.</summary>
    [TestMethod]
    public void ImportCommand_ReadsAnExistingJsonFile()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("import.json", "[{\"Name\":\"Docs\",\"Url\":\"https://example.test/docs\",\"Category\":\"Work\"}]");

            CommandExecution execution = CaptureCommand("import", "--file", "import.json");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.Contains("1 bookmarks successfully added!", execution.StandardOutput);
            Assert.AreEqual(string.Empty, execution.StandardError);
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies import's merge option loads bookmarks and reports a merge success.</summary>
    [TestMethod]
    public void ImportCommand_WithMergeOption_ReportsMergedBookmark()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("import.json", "[{\"Name\":\"Docs\",\"Url\":\"https://example.test/docs\",\"Category\":\"Work\"}]");

            CommandExecution execution = CaptureCommand("import", "--file", "import.json", "--merge");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.Contains("1 bookmarks successfully merged!", execution.StandardOutput);
            Assert.AreEqual(string.Empty, execution.StandardError);
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies help displays usage without creating a bookmark data file.</summary>
    [TestMethod]
    public void RootHelp_DisplaysUsageWithoutCreatingBookmarkStore()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution execution = CaptureCommand("--help");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.Contains("Usage:", execution.StandardOutput + execution.StandardError);
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Creates a service containing one bookmark fixture.</summary>
    /// <param name="name">The fixture bookmark name.</param>
    /// <param name="url">The fixture bookmark URL.</param>
    /// <param name="category">The fixture bookmark category.</param>
    private static object NewServiceWithBookmark(string name, string url, string category) =>
        NewServiceWithBookmarks((name, url, category));

    /// <summary>Creates a service preloaded with the supplied bookmark fixtures.</summary>
    /// <param name="values">The bookmark values used to initialize the service.</param>
    private static object NewServiceWithBookmarks(params (string Name, string Url, string Category)[] values)
    {
        object service = Activator.CreateInstance(ServiceType, nonPublic: true)!;
        Type bookmarkType = Application.GetType("Bookmarkr.Bookmark", throwOnError: true)!;
        Type bookmarkListType = typeof(List<>).MakeGenericType(bookmarkType);
        IList bookmarks = (IList)Activator.CreateInstance(bookmarkListType)!;
        foreach ((string name, string url, string category) in values)
        {
            _ = bookmarks.Add(Activator.CreateInstance(bookmarkType, name, url, category)!);
        }
        _ = Invoke(service, "Import", bookmarks, false);
        return service;
    }

    /// <summary>Finds a bookmark by its exact name in the supplied collection.</summary>
    /// <param name="bookmarks">The collection to search.</param>
    /// <param name="name">The exact bookmark name to find.</param>
    private static object FindBookmark(IList bookmarks, string name) =>
        bookmarks.Cast<object>().Single(bookmark => (string)bookmark.GetType().GetProperty("Name")!.GetValue(bookmark)! == name);

    /// <summary>Invokes a non-public service method for focused unit testing.</summary>
    /// <param name="service">The service instance whose method is invoked.</param>
    /// <param name="method">The name of the method to invoke.</param>
    /// <param name="arguments">The arguments passed to the method.</param>
    private static object? Invoke(object service, string method, params object?[] arguments) =>
        ServiceType.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(service, arguments);

    /// <summary>Asserts the name, URL, and category properties of a bookmark.</summary>
    /// <param name="bookmark">The bookmark object to inspect.</param>
    /// <param name="name">The expected bookmark name.</param>
    /// <param name="url">The expected bookmark URL.</param>
    /// <param name="category">The expected bookmark category.</param>
    private static void AssertBookmark(object bookmark, string name, string url, string category)
    {
        Type type = bookmark.GetType();
        Assert.AreEqual(name, type.GetProperty("Name")!.GetValue(bookmark));
        Assert.AreEqual(url, type.GetProperty("Url")!.GetValue(bookmark));
        Assert.AreEqual(category, type.GetProperty("Category")!.GetValue(bookmark));
    }

    private sealed record CommandExecution(int ExitCode, string StandardOutput, string StandardError);

    /// <summary>Runs the application entry point while capturing standard output and error.</summary>
    /// <param name="args">The command-line arguments passed to the application.</param>
    private static CommandExecution CaptureCommand(params string[] args)
    {
        TextWriter originalOutput = Console.Out;
        TextWriter originalError = Console.Error;
        using StringWriter output = new();
        using StringWriter error = new();
        try
        {
            File.WriteAllText("appsettings.json", "{}");
            Console.SetOut(output);
            Console.SetError(error);
            object? result = Application.EntryPoint!.Invoke(null, [args]);
            int exitCode = result is Task<int> task ? task.GetAwaiter().GetResult() : (int)result!;
            return new CommandExecution(exitCode, output.ToString(), error.ToString());
        }
        finally
        {
            Console.SetOut(originalOutput);
            Console.SetError(originalError);
        }
    }

    /// <summary>Captures standard output produced while the action runs.</summary>
    /// <param name="action">The action whose standard output should be captured.</param>
    private static string CaptureOutput(Action action)
    {
        TextWriter originalOutput = Console.Out;
        using StringWriter output = new();
        try
        {
            Console.SetOut(output);
            action();
            return output.ToString();
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }

    /// <summary>Runs a test in an isolated current working directory.</summary>
    /// <param name="action">The test action to execute in the temporary directory.</param>
    private static void InTemporaryDirectory(Action action)
    {
        string originalDirectory = Directory.GetCurrentDirectory();
        string temporaryDirectory = Path.Combine(Path.GetTempPath(), "BookmarkCategoryTests-" + Guid.NewGuid());
        _ = Directory.CreateDirectory(temporaryDirectory);
        try
        {
            Directory.SetCurrentDirectory(temporaryDirectory);
            action();
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }
}
