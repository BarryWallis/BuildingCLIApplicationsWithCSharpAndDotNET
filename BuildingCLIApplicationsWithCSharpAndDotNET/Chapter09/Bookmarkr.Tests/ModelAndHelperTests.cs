using Spectre.Console;
using System.Reflection;

namespace Bookmarkr09.Tests;

/// <summary>Verifies bookmark models and shared console helper behavior.</summary>
[TestClass]
[DoNotParallelize]
public sealed class ModelAndHelperTests
{
    private static readonly Assembly Application = Assembly.Load("Bookmarkr");
    private static readonly string[] ErrorMessages = ["first error", "second error"];
    private static readonly string[] WarningMessages = ["first warning", "second warning"];
    private static readonly string[] SuccessMessages = ["first success", "second success"];

    /// <summary>Verifies bookmark record equality uses the name, URL, and category.</summary>
    [TestMethod]

    public void Bookmark_RecordEquality_UsesNameUrlAndCategory()
    {
        Type bookmarkType = Application.GetType("Bookmarkr.Bookmark", throwOnError: true)!;
        object original = Activator.CreateInstance(bookmarkType, "Docs", "https://example.test/docs", "Work")!;
        object equal = Activator.CreateInstance(bookmarkType, "Docs", "https://example.test/docs", "Work")!;
        object changedName = Activator.CreateInstance(bookmarkType, "Other", "https://example.test/docs", "Work")!;
        object changedUrl = Activator.CreateInstance(bookmarkType, "Docs", "https://example.test/other", "Work")!;
        object changedCategory = Activator.CreateInstance(bookmarkType, "Docs", "https://example.test/docs", "Personal")!;

        Assert.AreEqual(original, equal);
        Assert.AreNotEqual(original, changedName);
        Assert.AreNotEqual(original, changedUrl);
        Assert.AreNotEqual(original, changedCategory);
        Assert.AreEqual("Docs", bookmarkType.GetProperty("Name")!.GetValue(original));
        Assert.AreEqual("https://example.test/docs", bookmarkType.GetProperty("Url")!.GetValue(original));
        Assert.AreEqual("Work", bookmarkType.GetProperty("Category")!.GetValue(original));
    }

    /// <summary>Verifies bookmark conflict record equality uses every field.</summary>
    [TestMethod]

    public void BookmarkConflictModel_RecordEquality_UsesAllFields()
    {
        Type conflictType = Application.GetType("Bookmarkr.BookmarkConflictModel", throwOnError: true)!;
        object original = Activator.CreateInstance(conflictType, "Old", "New", "https://example.test/shared")!;
        object equal = Activator.CreateInstance(conflictType, "Old", "New", "https://example.test/shared")!;
        object changedOldName = Activator.CreateInstance(conflictType, "Previous", "New", "https://example.test/shared")!;
        object changedNewName = Activator.CreateInstance(conflictType, "Old", "Renamed", "https://example.test/shared")!;
        object changedUrl = Activator.CreateInstance(conflictType, "Old", "New", "https://example.test/other")!;

        Assert.AreEqual(original, equal);
        Assert.AreNotEqual(original, changedOldName);
        Assert.AreNotEqual(original, changedNewName);
        Assert.AreNotEqual(original, changedUrl);
        Assert.AreEqual("Old", conflictType.GetProperty("OldName")!.GetValue(original));
        Assert.AreEqual("New", conflictType.GetProperty("NewName")!.GetValue(original));
        Assert.AreEqual("https://example.test/shared", conflictType.GetProperty("Url")!.GetValue(original));
    }

    /// <summary>Verifies the error helper writes each supplied message.</summary>
    [TestMethod]

    public void Helper_ShowErrorMessage_WritesEveryMessage()
    {
        AssertMessageMethod("ShowErrorMessage", ErrorMessages, "Error");
    }

    /// <summary>Verifies the warning helper writes each supplied message.</summary>
    [TestMethod]

    public void Helper_ShowWarningMessage_WritesEveryMessage()
    {
        AssertMessageMethod("ShowWarningMessage", WarningMessages, "Warning");
    }

    /// <summary>Verifies the success helper writes each supplied message.</summary>
    [TestMethod]

    public void Helper_ShowSuccessMessage_WritesEveryMessage()
    {
        AssertMessageMethod("ShowSuccessMessage", SuccessMessages, "SUCCESS");
    }

    /// <summary>Invokes a message helper and verifies its heading and messages are written.</summary>
    private static void AssertMessageMethod(string methodName, string[] messages, string heading)
    {
        Type helperType = Application.GetType("Helper", throwOnError: true)!;
        MethodInfo method = helperType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static)!;
        string output = Capture(() => method.Invoke(null, [messages]));

        Assert.Contains(heading, output);
        foreach (string message in messages)
        {
            Assert.Contains(message, output);
        }
    }

    /// <summary>Captures console output while the supplied action runs.</summary>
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
}
