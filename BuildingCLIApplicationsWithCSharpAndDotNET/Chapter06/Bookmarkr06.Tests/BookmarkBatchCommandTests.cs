using System.Reflection;

namespace Bookmarkr06.Tests;

[TestClass]
[DoNotParallelize]
public sealed class BookmarkBatchCommandTests
{
    private static readonly Assembly Application = Assembly.Load("Bookmarkr");

    /// <summary>Verifies batch additions report each success and its position without implicit persistence.</summary>
    [TestMethod]
    public void Add_MultipleValues_ReportsSuccessAndPositionForEachBookmark()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution execution = CaptureCommand("link", "add", "--name", "First link", "Second", "--url", "https://example.test/1", "https://example.test/2", "--category", "Read later", "Cooking");

            Assert.AreEqual(0, execution.ExitCode);
            string[] expectedLines = ["Bookmark successfully added!", "1", "1", "Bookmark successfully added!", "2", "2"];
            string[] actualLines = execution.StandardOutput.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries);
            Assert.AreSequenceEqual(expectedLines, actualLines);
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies invalid batches are rejected before the add action runs.</summary>
    /// <param name="scenario">The invalid input scenario to exercise.</param>
    [TestMethod]
    [DataRow("urlCount")]
    [DataRow("categoryCount")]
    [DataRow("invalidSecondUrl")]
    [DataRow("blankSecondName")]
    [DataRow("invalidSecondCategory")]
    public void Add_InvalidBatch_RejectsAllValuesBeforeRunningAction(string scenario)
    {
        InTemporaryDirectory(() =>
        {
            string[] args = scenario switch
            {
                "urlCount" => ["link", "add", "-n", "Third", "Fourth", "-u", "https://example.test/3"],
                "categoryCount" => ["link", "add", "-n", "Third", "Fourth", "-u", "https://example.test/3", "https://example.test/4", "-c", "Cooking", "Read later", "Tech books"],
                "invalidSecondUrl" => ["link", "add", "-n", "Third", "Fourth", "-u", "https://example.test/3", "not-a-url"],
                "blankSecondName" => ["link", "add", "-n", "Third", " ", "-u", "https://example.test/3", "https://example.test/4"],
                "invalidSecondCategory" => ["link", "add", "-n", "Third", "Fourth", "-u", "https://example.test/3", "https://example.test/4", "-c", "Cooking", "Invalid"],
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };

            CommandExecution execution = CaptureCommand(args);

            Assert.AreNotEqual(0, execution.ExitCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(execution.StandardOutput + execution.StandardError));
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies invalid update batches are rejected before the update action runs.</summary>
    /// <param name="scenario">The invalid input scenario to exercise.</param>
    [TestMethod]
    [DataRow("urlCount")]
    [DataRow("categoryCount")]
    [DataRow("invalidSecondUrl")]
    [DataRow("blankSecondName")]
    [DataRow("invalidSecondCategory")]
    public void Update_InvalidBatch_RejectsAllValuesBeforeRunningAction(string scenario)
    {
        InTemporaryDirectory(() =>
        {
            string[] args = scenario switch
            {
                "urlCount" => ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1"],
                "categoryCount" => ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1", "https://example.test/2", "-c", "Cooking", "Read later", "Tech books"],
                "invalidSecondUrl" => ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1", "not-a-url"],
                "blankSecondName" => ["link", "update", "-n", "First", " ", "-u", "https://example.test/1", "https://example.test/2"],
                "invalidSecondCategory" => ["link", "update", "-n", "First", "Second", "-u", "https://example.test/1", "https://example.test/2", "-c", "Cooking", "Invalid"],
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };

            CommandExecution execution = CaptureCommand(args);

            Assert.AreNotEqual(0, execution.ExitCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(execution.StandardOutput + execution.StandardError));
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies add rejects missing required values and blank URLs.</summary>
    /// <param name="scenario">The missing or blank value scenario to exercise.</param>
    [TestMethod]
    [DataRow("missingName")]
    [DataRow("missingUrl")]
    [DataRow("blankUrl")]
    public void Add_MissingOrBlankRequiredInput_ReturnsValidationError(string scenario)
    {
        InTemporaryDirectory(() =>
        {
            string[] args = scenario switch
            {
                "missingName" => ["link", "add", "--url", "https://example.test/3"],
                "missingUrl" => ["link", "add", "--name", "Third"],
                "blankUrl" => ["link", "add", "--name", "Third", "--url", " "],
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };

            CommandExecution execution = CaptureCommand(args);

            Assert.AreNotEqual(0, execution.ExitCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(execution.StandardError));
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies removing an unknown name warns and does not create a file.</summary>
    [TestMethod]
    public void Remove_MissingName_ReportsWarningAndDoesNotCreateStore()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution execution = CaptureCommand("link", "remove", "--name", "Missing");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.Contains("No link with the name 'Missing' exists.", execution.StandardOutput);
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies updating an unknown name reports an error without creating a file.</summary>
    [TestMethod]
    public void Update_MissingName_ReportsErrorAndDoesNotCreateStore()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution execution = CaptureCommand("link", "update", "--name", "Missing", "--url", "https://example.test/updated");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.Contains("The 'name' to be updated cannot be found.", execution.StandardOutput);
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
    }

    /// <summary>Verifies an absolute non-HTTP URL is accepted by the add command.</summary>
    [TestMethod]
    public void Add_AbsoluteNonHttpUrlIsAccepted()
    {
        InTemporaryDirectory(() =>
        {
            CommandExecution execution = CaptureCommand("link", "add", "--name", "Email", "--url", "mailto:team@example.test");

            Assert.AreEqual(0, execution.ExitCode);
            Assert.AreSequenceEqual(
                ["Bookmark successfully added!", "1"], execution.StandardOutput.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries));
            Assert.IsFalse(File.Exists("bookmarkr.dat"));
        });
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

    /// <summary>Runs a test in an isolated current working directory.</summary>
    /// <param name="action">The test action to execute in the temporary directory.</param>
    private static void InTemporaryDirectory(Action action)
    {
        string originalDirectory = Directory.GetCurrentDirectory();
        string temporaryDirectory = Path.Combine(Path.GetTempPath(), "BookmarkBatchTests-" + Guid.NewGuid());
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
