using System.Reflection;
using System.Text.Json;

namespace BookMarkr.Tests;

[TestClass]
[DoNotParallelize]
public sealed class CategoryUpdateTests
{
    private static readonly Assembly Application = Assembly.Load("Bookmarkr");
    private static readonly Type ServiceType = Application.GetType("BookMarkr.BookmarkService", throwOnError: true)!;
    private static readonly MethodInfo UpdateLink = ServiceType.GetMethod("UpdateLink", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo WriteBookmarks = ServiceType.GetMethod("WriteBookmarks", BindingFlags.Instance | BindingFlags.NonPublic)!;

    [TestMethod]
    [DataRow(null, "Work")]
    [DataRow("Personal", "Personal")]
    [DataRow("No category", "No category")]
    public void UpdateLink_ChangesUrlAndPreservesOrReplacesCategory(string? category, string expectedCategory)
    {
        InTemporaryDirectory(() =>
        {
            SeedBookmark();
            object service = Activator.CreateInstance(ServiceType, nonPublic: true)!;

            _ = UpdateLink.Invoke(service, ["Docs", "https://example.test/updated", category]);
            _ = WriteBookmarks.Invoke(service, null);

            AssertBookmark("Docs", "https://example.test/updated", expectedCategory);
        });
    }

    [TestMethod]
    public void UpdateCommand_WithoutCategory_UsesDefaultCategory()
    {
        InTemporaryDirectory(static () =>
        {
            SeedBookmark();

            int exitCode = InvokeCommand("link", "update", "--name", "Docs", "--url", "https://example.test/updated");

            Assert.AreEqual(0, exitCode);
            AssertBookmark("Docs", "https://example.test/updated", "No category");
        });
    }

    [TestMethod]
    [DataRow("--category", "Social media")]
    [DataRow("-c", "No category")]
    public void UpdateCommand_WithCategory_ReplacesExistingCategory(string option, string category)
    {
        InTemporaryDirectory(() =>
        {
            SeedBookmark();

            int exitCode = InvokeCommand("link", "update", "--name", "Docs", "--url", "https://example.test/updated", option, category);

            Assert.AreEqual(0, exitCode);
            AssertBookmark("Docs", "https://example.test/updated", category);
        });
    }

    [TestMethod]
    public void AddCommand_WithoutCategory_UsesDefaultCategory()
    {
        InTemporaryDirectory(static () =>
        {
            int exitCode = InvokeCommand("link", "add", "--name", "Docs", "--url", "https://example.test/original");

            Assert.AreEqual(0, exitCode);
            AssertBookmark("Docs", "https://example.test/original", "No category");
        });
    }

    private static int InvokeCommand(params string[] args)
    {
        object? result = Application.EntryPoint!.Invoke(null, [args]);
        return result is Task<int> task ? task.GetAwaiter().GetResult() : (int)result!;
    }

    private static void SeedBookmark()
    {
        File.WriteAllText("bookmarkr.dat", "[{\"Name\":\"Docs\",\"Url\":\"https://example.test/original\",\"Category\":\"Work\"}]");
    }

    private static void AssertBookmark(string name, string url, string category)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText("bookmarkr.dat"));
        Assert.AreEqual(1, document.RootElement.GetArrayLength());
        JsonElement bookmark = document.RootElement[0];
        Assert.AreEqual(name, bookmark.GetProperty("Name").GetString());
        Assert.AreEqual(url, bookmark.GetProperty("Url").GetString());
        Assert.AreEqual(category, bookmark.GetProperty("Category").GetString());
    }

    private static void InTemporaryDirectory(Action action)
    {
        string originalDirectory = Directory.GetCurrentDirectory();
        string temporaryDirectory = Path.Combine(Path.GetTempPath(), "BookmarkCategoryTests-" + Guid.NewGuid());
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
    public void UpdateCommand_MultipleCategoriesArePairedByPosition()
    {
        InTemporaryDirectory(static () =>
        {
            File.WriteAllText("bookmarkr.dat", "[{\"Name\":\"Docs\",\"Url\":\"https://example.test/original-docs\",\"Category\":\"Work\"},{\"Name\":\"Second\",\"Url\":\"https://example.test/original-second\",\"Category\":\"Cooking\"}]");

            int exitCode = InvokeCommand("link", "update", "-n", "Docs", "Second", "-u", "https://example.test/updated-docs", "https://example.test/updated-second", "-c", "Read later", "Social media");

            Assert.AreEqual(0, exitCode);
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText("bookmarkr.dat"));
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            Assert.AreEqual("Docs", document.RootElement[0].GetProperty("Name").GetString());
            Assert.AreEqual("https://example.test/updated-docs", document.RootElement[0].GetProperty("Url").GetString());
            Assert.AreEqual("Read later", document.RootElement[0].GetProperty("Category").GetString());
            Assert.AreEqual("Second", document.RootElement[1].GetProperty("Name").GetString());
            Assert.AreEqual("https://example.test/updated-second", document.RootElement[1].GetProperty("Url").GetString());
            Assert.AreEqual("Social media", document.RootElement[1].GetProperty("Category").GetString());
        });
    }

    [TestMethod]
    public void RootCommand_PrintsGreetingAndCreatesAnEmptyBookmarkStore()
    {
        InTemporaryDirectory(static () =>
        {
            CommandExecution execution = CaptureCommand();

            Assert.AreEqual(0, execution.ExitCode);
            Assert.AreEqual("Hello from the root command!" + Environment.NewLine, execution.StandardOutput);
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText("bookmarkr.dat"));
            Assert.AreEqual(0, document.RootElement.GetArrayLength());
        });
    }

    [TestMethod]
    public void LinkList_PrintsStoredBookmarkAndPreservesItsData()
    {
        InTemporaryDirectory(static () =>
        {
            SeedBookmark();

            CommandExecution execution = CaptureCommand("link", "--list");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.AreEqual("Name: Docs | URL: https://example.test/original | Category: Work" + Environment.NewLine, execution.StandardOutput);
            AssertBookmark("Docs", "https://example.test/original", "Work");
        });
    }

    [TestMethod]
    public void BareLink_ReportsMissingActionWithoutSettingFailureExitStatus()
    {
        InTemporaryDirectory(static () =>
        {
            SeedBookmark();

            CommandExecution execution = CaptureCommand("link");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.Contains("The 'link' command requires a subcommand or the --list option.", execution.StandardOutput);
            AssertBookmark("Docs", "https://example.test/original", "Work");
        });
    }

    [TestMethod]
    public void RootHelp_DisplaysUsageWithoutInvokingAnAction()
    {
        InTemporaryDirectory(static () =>
        {
            CommandExecution execution = CaptureCommand("--help");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.Contains("Usage:", execution.StandardOutput + execution.StandardError);
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText("bookmarkr.dat"));
            Assert.AreEqual(0, document.RootElement.GetArrayLength());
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
}
