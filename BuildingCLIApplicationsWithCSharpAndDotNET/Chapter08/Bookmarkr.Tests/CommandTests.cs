using Spectre.Console;
using System.Reflection;
using System.Text.Json;

namespace Bookmarkr.Tests;

[TestClass]
[DoNotParallelize]
public sealed class CommandTests
{
    private static readonly Assembly Application = Assembly.Load("Bookmarkr");
    private static readonly string NewLine = Environment.NewLine;

    [TestMethod]
    public void RootCommand_PrintsGreeting()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand();

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("Hello from the root command!", result.StandardOutput);
        });
    }

    [TestMethod]
    public void RootHelp_ShowsUsage()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("--help");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("Usage:", result.StandardOutput + result.StandardError);
        });
    }

    [TestMethod]
    public void LinkWithoutAction_ReportsError()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("requires a subcommand or the --list option", result.StandardOutput);
        });
    }

    [TestMethod]
    public void LinkList_PrintsSeedBookmarksInOrder()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link", "--list");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("Name: Packt Publishing | URL: https://packtpub.com/ | Category: Tech Books", result.StandardOutput);
            Assert.Contains("Name: Mercedes-Benz | URL: https://www.mercedes-benz.com/ | Category: Cars", result.StandardOutput);
            Assert.IsLessThan(result.StandardOutput.IndexOf("Name: Audi cars", StringComparison.Ordinal), result.StandardOutput.IndexOf("Name: Packt Publishing", StringComparison.Ordinal));
        });
    }

    [TestMethod]
    public void AddLink_AddsBookmarkAndReportsNewTotal()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link", "add", "--name", "Docs", "--url", "https://example.test/docs", "--category", "Read later");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("Bookmark successfully added!", result.StandardOutput);
            Assert.Contains("14", result.StandardOutput);
        });
    }

    [TestMethod]
    public void AddLink_AcceptsAbsoluteNonWebUrl()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link", "add", "--name", "Email", "--url", "mailto:team@example.test");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("Bookmark successfully added!", result.StandardOutput);
            Assert.Contains("14", result.StandardOutput);
        });
    }

    [TestMethod]
    public void AddLink_BatchPairsValuesAndAcceptsOneSharedCategory()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link", "add", "-n", "First", "Second", "-u", "https://example.test/1", "https://example.test/2", "-c", "Cooking");

            Assert.AreEqual(0, result.ExitCode);
            Assert.AreEqual(2, CountOccurrences(result.StandardOutput, "Bookmark successfully added!"));
            Assert.Contains("14", result.StandardOutput);
            Assert.Contains("15", result.StandardOutput);
        });
    }

    [TestMethod]
    [DataRow("urlCount")]
    [DataRow("categoryCount")]
    [DataRow("invalidUrl")]
    [DataRow("blankName")]
    [DataRow("invalidCategory")]
    public void AddLink_InvalidBatch_IsRejectedBeforeAction(string scenario)
    {
        InTemporaryDirectory(() =>
        {
            string[] arguments = scenario switch
            {
                "urlCount" => ["link", "add", "-n", "First", "Second", "-u", "https://example.test/1"],
                "categoryCount" => ["link", "add", "-n", "First", "Second", "-u", "https://example.test/1", "https://example.test/2", "-c", "Cooking", "Tech books", "No category"],
                "invalidUrl" => ["link", "add", "-n", "First", "Second", "-u", "https://example.test/1", "not a URL"],
                "blankName" => ["link", "add", "-n", "First", " ", "-u", "https://example.test/1", "https://example.test/2"],
                "invalidCategory" => ["link", "add", "-n", "First", "-u", "https://example.test/1", "-c", "Invalid"],
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };
            CommandExecution result = InvokeCommand(arguments);

            Assert.AreNotEqual(0, result.ExitCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.StandardOutput + result.StandardError));
            Assert.IsFalse(result.StandardOutput.Contains("Bookmark successfully added!", StringComparison.Ordinal));
        });
    }

    [TestMethod]
    public void UpdateLink_ExistingBookmark_ReportsSuccess()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link", "update", "--name", "Tesla", "--url", "https://example.test/tesla", "--category", "Cooking");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("Bookmark successfully updated!", result.StandardOutput);
        });
    }

    [TestMethod]
    public void UpdateLink_BatchPairsNamesUrlsAndCategories()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link", "update", "-n", "Tesla", "BMW", "-u", "https://example.test/tesla", "https://example.test/bmw", "-c", "Cooking", "Read later");

            Assert.AreEqual(0, result.ExitCode);
            Assert.AreEqual(2, CountOccurrences(result.StandardOutput, "Bookmark successfully updated!"));
            Assert.Contains("1", result.StandardOutput);
            Assert.Contains("2", result.StandardOutput);
        });
    }

    [TestMethod]
    [DataRow("urlCount")]
    [DataRow("categoryCount")]
    public void UpdateLink_InvalidBatch_IsRejectedBeforeAction(string scenario)
    {
        InTemporaryDirectory(() =>
        {
            string[] arguments = scenario == "urlCount"
                ? ["link", "update", "-n", "Tesla", "BMW", "-u", "https://example.test/tesla"]
                : ["link", "update", "-n", "Tesla", "BMW", "-u", "https://example.test/tesla", "https://example.test/bmw", "-c", "Cooking", "Tech books", "No category"];
            CommandExecution result = InvokeCommand(arguments);

            Assert.AreNotEqual(0, result.ExitCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.StandardOutput + result.StandardError));
            Assert.IsFalse(result.StandardOutput.Contains("Bookmark successfully updated!", StringComparison.Ordinal));
        });
    }

    [TestMethod]
    public void RemoveLink_ExistingBookmark_ReportsSuccess()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link", "remove", "--name", "Tesla");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("Bookmark successfully removed!", result.StandardOutput);
        });
    }

    [TestMethod]
    public void RemoveLink_MultipleNames_InvokesRemovalForEachName()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link", "remove", "--name", "Tesla", "BMW");

            Assert.AreEqual(0, result.ExitCode);
            Assert.AreEqual(2, CountOccurrences(result.StandardOutput, "Bookmark successfully removed!"));
        });
    }

    [TestMethod]
    public void ShowLink_PrintsRequestedBookmarkAndWarnsForMissingName()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("link", "show", "--name", "Tesla", "Missing");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("Tesla", result.StandardOutput);
            Assert.Contains("https://www.tesla.com/", result.StandardOutput);
            Assert.Contains("Bookmark with name 'Missing' not found.", result.StandardOutput);
        });
    }

    [TestMethod]
    public void Export_WritesAllBookmarksAsJson()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("export", "--file", "bookmarks.json");

            Assert.AreEqual(0, result.ExitCode);
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText("bookmarks.json"));
            Assert.AreEqual(JsonValueKind.Array, document.RootElement.ValueKind);
            Assert.AreEqual(13, document.RootElement.GetArrayLength());
            Assert.AreEqual("Packt Publishing", document.RootElement[0].GetProperty("Name").GetString());
        });
    }

    [TestMethod]
    public void Export_PathContainingDirectory_ReportsInvalidFileName()
    {
        InTemporaryDirectory(() =>
        {
            string outputPath = Path.Combine("missing", "bookmarks.json");
            CommandExecution result = InvokeCommand("export", "--file", outputPath);

            Assert.AreEqual(1, result.ExitCode);
            Assert.Contains("Character not allowed in a file name", result.StandardError);
            Assert.IsFalse(File.Exists(outputPath));
        });
    }

    [TestMethod]
    public void Export_ExistingDirectory_ReportsAccessFailure()
    {
        InTemporaryDirectory(static () =>
        {
            _ = Directory.CreateDirectory("output");
            CommandExecution result = InvokeCommand("export", "--file", "output");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("Insufficient permissions to access the file", result.StandardOutput);
        });
    }

    [TestMethod]
    public void Export_RequiresOutputFile()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("export");

            Assert.AreNotEqual(0, result.ExitCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.StandardOutput + result.StandardError));
        });
    }

    [TestMethod]
    public void Import_ValidFile_LoadsBookmarksAndReportsCount()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("input.json", "[{\"Name\":\"Imported\",\"Url\":\"https://example.test/imported\",\"Category\":\"Reading\"}]");
            CommandExecution result = InvokeCommand("import", "--file", "input.json");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("1 bookmarks successfully added!", result.StandardOutput);
        });
    }

    [TestMethod]
    public void Import_MergeOption_ReportsMergedCount()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("input.json", "[{\"Name\":\"Imported\",\"Url\":\"https://example.test/imported\",\"Category\":\"Reading\"}]");
            CommandExecution result = InvokeCommand("import", "--file", "input.json", "--merge");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("1 bookmarks successfully merged!", result.StandardOutput);
        });
    }

    [TestMethod]
    public void Import_InvalidJson_IsHandledWithoutEscapingException()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("input.json", "not-json");
            CommandExecution result = InvokeCommand("import", "--file", "input.json");

            Assert.AreEqual(0, result.ExitCode);
            Assert.IsFalse(result.StandardOutput.Contains("successfully added", StringComparison.Ordinal));
        });
    }

    [TestMethod]
    public void Import_NonWebBookmark_IsSkipped()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("input.json", "[{\"Name\":\"Email\",\"Url\":\"mailto:team@example.test\",\"Category\":\"Work\"}]");
            CommandExecution result = InvokeCommand("import", "--file", "input.json");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("is invalid and", result.StandardOutput);
            Assert.Contains("will be skipped.", result.StandardOutput);
            Assert.Contains("0 bookmarks successfully added!", result.StandardOutput);
        });
    }

    [TestMethod]
    public void Import_ExistingOnlyOptionRejectsMissingFile()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("import", "--file", "missing.json");

            Assert.AreNotEqual(0, result.ExitCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.StandardOutput + result.StandardError));
        });
    }

    [TestMethod]
    public void CategoryChange_MissingName_ReportsErrorWithoutPrompt()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution result = InvokeCommand("category", "change", "--for-name", "Missing");

            Assert.AreEqual(0, result.ExitCode);
            Assert.Contains("cannot be found", result.StandardOutput);
        });
    }

    private static CommandExecution InvokeCommand(params string[] arguments)
    {
        TextWriter originalOutput = Console.Out;
        TextWriter originalError = Console.Error;
        IAnsiConsole originalAnsiConsole = AnsiConsole.Console;
        using StringWriter output = new();
        using StringWriter error = new();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Out = new AnsiConsoleOutput(output),
                Ansi = AnsiSupport.No
            });
            object? invocation = Application.EntryPoint!.Invoke(null, [arguments]);
            int exitCode = invocation is Task<int> task ? task.GetAwaiter().GetResult() : (int)invocation!;
            return new CommandExecution(exitCode, output.ToString(), error.ToString());
        }
        finally
        {
            AnsiConsole.Console = originalAnsiConsole;
            Console.SetOut(originalOutput);
            Console.SetError(originalError);
        }
    }

    private static void InTemporaryDirectory(Action action)
    {
        string originalDirectory = Directory.GetCurrentDirectory();
        string temporaryDirectory = Path.Combine(Path.GetTempPath(), "BookmarkrChapter08Tests-" + Guid.NewGuid());
        _ = Directory.CreateDirectory(temporaryDirectory);
        try
        {
            Directory.SetCurrentDirectory(temporaryDirectory);
            File.WriteAllText("appsettings.json", "{\"Serilog\":{\"MinimumLevel\":{\"Default\":\"Fatal\"}}}");
            action();
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
            Directory.Delete(temporaryDirectory, recursive: true);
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

    private sealed record CommandExecution(int ExitCode, string StandardOutput, string StandardError);
}
