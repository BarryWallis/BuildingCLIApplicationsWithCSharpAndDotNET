using System.Reflection;
using System.Text.Json;

namespace BookMarkr.Tests;

[TestClass]
[DoNotParallelize]
public sealed class BookmarkBatchCommandTests
{
    private static readonly Assembly Application = Assembly.Load("Bookmarkr");
    private const string Seed = "[{\"Name\":\"First\",\"Url\":\"https://example.test/old1\",\"Category\":\"Cooking\"},{\"Name\":\"Second\",\"Url\":\"https://example.test/old2\",\"Category\":\"Cooking\"}]";

    [TestMethod]
    public void Add_MultipleValues_PairsNamesUrlsAndCategories()
    {
        InTemporaryDirectory(static () =>
        {
            int exitCode = InvokeCommand("link", "add", "--name", "First link", "Second", "--url", "https://example.test/1", "https://example.test/2", "--category", "Read later", "Cooking");

            Assert.AreEqual(0, exitCode);
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "First link", "https://example.test/1", "Read later");
            AssertBookmark(document.RootElement[1], "Second", "https://example.test/2", "Cooking");
        });
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Add_MultipleValues_UsesDefaultOrSharedCategory(bool useCategory)
    {
        InTemporaryDirectory(() =>
        {
            string[] args = useCategory
                ? ["link", "add", "--name", "First link", "Second", "--url", "https://example.test/1", "https://example.test/2", "--category", "Tech books"]
                : ["link", "add", "--name", "First link", "Second", "--url", "https://example.test/1", "https://example.test/2"];

            int exitCode = InvokeCommand(args);

            Assert.AreEqual(0, exitCode);
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            string category = useCategory ? "Tech books" : "No category";
            AssertBookmark(document.RootElement[0], "First link", "https://example.test/1", category);
            AssertBookmark(document.RootElement[1], "Second", "https://example.test/2", category);
        });
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Update_MultipleValues_UsesDefaultOrSharedCategory(bool useCategory)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Seed);
            string[] args = useCategory
                ? ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1", "https://example.test/2", "-c", "Tech books"]
                : ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1", "https://example.test/2"];

            int exitCode = InvokeCommand(args);

            Assert.AreEqual(0, exitCode);
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            string category = useCategory ? "Tech books" : "No category";
            AssertBookmark(document.RootElement[0], "First", "https://example.test/1", category);
            AssertBookmark(document.RootElement[1], "Second", "https://example.test/2", category);
        });
    }

    [TestMethod]
    public void Remove_MultipleNames_RemovesEachBookmark()
    {
        InTemporaryDirectory(static () =>
        {
            File.WriteAllText("bookmarkr.dat", Seed);

            int exitCode = InvokeCommand("link", "remove", "--name", "First", "Second");

            Assert.AreEqual(0, exitCode);
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(0, document.RootElement.GetArrayLength());
        });
    }

    [TestMethod]
    [DataRow("urlCount")]
    [DataRow("categoryCount")]
    [DataRow("invalidSecondUrl")]
    [DataRow("blankSecondName")]
    [DataRow("invalidSecondCategory")]
    public void Add_InvalidBatch_ReportsErrorAndLeavesBookmarksUnchanged(string scenario)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Seed);
            string[] args = scenario switch
            {
                "urlCount" => ["link", "add", "-n", "Third", "Fourth", "-u", "https://example.test/3"],
                "categoryCount" => ["link", "add", "-n", "Third", "Fourth", "-u", "https://example.test/3", "https://example.test/4", "-c", "Cooking", "Read later", "Tech books"],
                "invalidSecondUrl" => ["link", "add", "-n", "Third", "Fourth", "-u", "https://example.test/3", "not-a-url"],
                "blankSecondName" => ["link", "add", "-n", "Third", " ", "-u", "https://example.test/3", "https://example.test/4"],
                "invalidSecondCategory" => ["link", "add", "-n", "Third", "Fourth", "-u", "https://example.test/3", "https://example.test/4", "-c", "Cooking", "Invalid"],
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };

            int exitCode = InvokeCommand(args);

            Assert.AreNotEqual(0, exitCode);
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "First", "https://example.test/old1", "Cooking");
            AssertBookmark(document.RootElement[1], "Second", "https://example.test/old2", "Cooking");
        });
    }

    [TestMethod]
    [DataRow("urlCount")]
    [DataRow("categoryCount")]
    [DataRow("invalidSecondUrl")]
    [DataRow("blankSecondName")]
    [DataRow("invalidSecondCategory")]
    public void Update_InvalidBatch_ReportsErrorAndLeavesBookmarksUnchanged(string scenario)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Seed);
            string[] args = scenario switch
            {
                "urlCount" => ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1"],
                "categoryCount" => ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1", "https://example.test/2", "-c", "Cooking", "Read later", "Tech books"],
                "invalidSecondUrl" => ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1", "not-a-url"],
                "blankSecondName" => ["link", "update", "-n", "First", " ", "-u", "https://example.test/1", "https://example.test/2"],
                "invalidSecondCategory" => ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1", "https://example.test/2", "-c", "Cooking", "Invalid"],
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };

            int exitCode = InvokeCommand(args);

            Assert.AreNotEqual(0, exitCode);
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "First", "https://example.test/old1", "Cooking");
            AssertBookmark(document.RootElement[1], "Second", "https://example.test/old2", "Cooking");
        });
    }

    private static int InvokeCommand(params string[] args)
    {
        object? result = Application.EntryPoint!.Invoke(null, [args]);
        return result is Task<int> task ? task.GetAwaiter().GetResult() : (int)result!;
    }

    private static JsonDocument ReadBookmarks() => JsonDocument.Parse(File.ReadAllText("bookmarkr.dat"));

    private static void AssertBookmark(JsonElement bookmark, string name, string url, string category)
    {
        Assert.AreEqual(name, bookmark.GetProperty("Name").GetString());
        Assert.AreEqual(url, bookmark.GetProperty("Url").GetString());
        Assert.AreEqual(category, bookmark.GetProperty("Category").GetString());
    }

    private static void InTemporaryDirectory(Action action)
    {
        string originalDirectory = Directory.GetCurrentDirectory();
        string temporaryDirectory = Path.Combine(Path.GetTempPath(), "BookmarkBatchTests-" + Guid.NewGuid());
        Directory.CreateDirectory(temporaryDirectory);
        try
        {
            Directory.SetCurrentDirectory(temporaryDirectory);
            action();
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
            File.Delete(Path.Combine(temporaryDirectory, "bookmarkr.dat"));
            Directory.Delete(temporaryDirectory);
        }
    }

    [TestMethod]
    public void Add_MultipleValues_PrintsSuccessCountAndPositionForEachBookmark()
    {
        InTemporaryDirectory(static () =>
        {
            CommandExecution execution = CaptureCommand("link", "add", "-n", "First link", "Second", "-u", "https://example.test/1", "https://example.test/2", "-c", "Read later", "Cooking");

            Assert.AreEqual(0, execution.ExitCode);
            string[] expectedLines = ["Bookmark successfully added!", "1", "1", "Bookmark successfully added!", "2", "2"];
            string[] actualLines = execution.StandardOutput.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries);
            CollectionAssert.AreEqual(expectedLines, actualLines);
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "First link", "https://example.test/1", "Read later");
            AssertBookmark(document.RootElement[1], "Second", "https://example.test/2", "Cooking");
        });
    }

    [TestMethod]
    public void Add_DuplicateItemDoesNotPreventLaterItemsFromBeingAdded()
    {
        InTemporaryDirectory(static () =>
        {
            File.WriteAllText("bookmarkr.dat", Seed);

            CommandExecution execution = CaptureCommand("link", "add", "-n", "First", "Third", "-u", "https://example.test/duplicate", "https://example.test/3");

            Assert.AreEqual(0, execution.ExitCode);
            StringAssert.Contains(execution.StandardOutput, "A link with the name 'First' already exists. It will not be added");
            StringAssert.Contains(execution.StandardOutput, "Bookmark successfully added!");
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(3, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "First", "https://example.test/old1", "Cooking");
            AssertBookmark(document.RootElement[2], "Third", "https://example.test/3", "No category");
        });
    }

    [TestMethod]
    public void Update_MissingItemDoesNotPreventLaterItemsFromBeingUpdated()
    {
        InTemporaryDirectory(static () =>
        {
            File.WriteAllText("bookmarkr.dat", Seed);

            CommandExecution execution = CaptureCommand("link", "update", "-n", "Missing", "Second", "-u", "https://example.test/missing", "https://example.test/updated-second");

            Assert.AreEqual(0, execution.ExitCode);
            StringAssert.Contains(execution.StandardOutput, "The 'name' to be updated cannot be found.");
            StringAssert.Contains(execution.StandardOutput, "Bookmark successfully updated!");
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "First", "https://example.test/old1", "Cooking");
            AssertBookmark(document.RootElement[1], "Second", "https://example.test/updated-second", "No category");
        });
    }

    [TestMethod]
    public void Remove_MissingItemDoesNotPreventLaterItemsFromBeingRemoved()
    {
        InTemporaryDirectory(static () =>
        {
            File.WriteAllText("bookmarkr.dat", Seed);

            CommandExecution execution = CaptureCommand("link", "remove", "-n", "Missing", "Second");

            Assert.AreEqual(0, execution.ExitCode);
            StringAssert.Contains(execution.StandardOutput, "No link with the name 'Missing' exists. No link was removed.");
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(1, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "First", "https://example.test/old1", "Cooking");
        });
    }

    [TestMethod]
    [DataRow("missingName")]
    [DataRow("missingUrl")]
    [DataRow("blankUrl")]
    public void Add_RequiredOrNonblankUrlValidationRejectsInvalidInput(string scenario)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Seed);
            string[] args = scenario switch
            {
                "missingName" => ["link", "add", "--url", "https://example.test/3"],
                "missingUrl" => ["link", "add", "--name", "Third"],
                "blankUrl" => ["link", "add", "--name", "Third", "--url", " "],
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };

            CommandExecution execution = CaptureCommand(args);

            Assert.AreNotEqual(0, execution.ExitCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(execution.StandardOutput + execution.StandardError));
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "First", "https://example.test/old1", "Cooking");
            AssertBookmark(document.RootElement[1], "Second", "https://example.test/old2", "Cooking");
        });
    }

    [TestMethod]
    public void Add_AbsoluteNonHttpUrlIsAcceptedWithoutBatchPositionOutput()
    {
        InTemporaryDirectory(static () =>
        {
            CommandExecution execution = CaptureCommand("link", "add", "--name", "Email", "--url", "mailto:team@example.test");

            Assert.AreEqual(0, execution.ExitCode);
            string[] expectedLines = ["Bookmark successfully added!", "1"];
            string[] actualLines = execution.StandardOutput.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries);
            CollectionAssert.AreEqual(expectedLines, actualLines);
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(1, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "Email", "mailto:team@example.test", "No category");
        });
    }

    private sealed record CommandExecution(int ExitCode, string StandardOutput, string StandardError);

    private static CommandExecution CaptureCommand(params string[] args)
    {
        TextWriter originalOutput = Console.Out;
        TextWriter originalError = Console.Error;
        using StringWriter output = new();
        using StringWriter error = new();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            int exitCode = InvokeCommand(args);
            return new CommandExecution(exitCode, output.ToString(), error.ToString());
        }
        finally
        {
            Console.SetOut(originalOutput);
            Console.SetError(originalError);
        }
    }
    [TestMethod]
    [DataRow("missingName", "Provide the same number of names and URLs.")]
    [DataRow("missingUrl", "Provide the same number of names and URLs.")]
    [DataRow("blankUrl", "The 'url' option is required.")]
    public void Add_InvalidRequiredInputs_ReportSpecificDiagnosticAndPreserveBookmarks(string scenario, string expectedDiagnostic)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", Seed);
            string[] args = scenario switch
            {
                "missingName" => ["link", "add", "--url", "https://example.test/3"],
                "missingUrl" => ["link", "add", "--name", "Third"],
                "blankUrl" => ["link", "add", "--name", "Third", "--url", " "],
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };

            CommandExecution execution = CaptureCommand(args);

            Assert.AreNotEqual(0, execution.ExitCode);
            Assert.Contains(expectedDiagnostic, execution.StandardError);
            using JsonDocument document = ReadBookmarks();
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            AssertBookmark(document.RootElement[0], "First", "https://example.test/old1", "Cooking");
            AssertBookmark(document.RootElement[1], "Second", "https://example.test/old2", "Cooking");
        });
    }

}
