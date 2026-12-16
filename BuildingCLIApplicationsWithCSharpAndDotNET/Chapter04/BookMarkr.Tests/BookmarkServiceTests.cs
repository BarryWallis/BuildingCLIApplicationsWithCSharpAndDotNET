using System.Collections;
using System.Reflection;

namespace Bookmarkr04.Tests;

[TestClass]
[DoNotParallelize]
public sealed class BookmarkServiceTests
{
    private static readonly Type ServiceType = Assembly.Load("BookMarkr").GetType("BookMarkr.BookmarkService", throwOnError: true)!;
    private static readonly MethodInfo AddLinkMethod = ServiceType.GetMethod("AddLink", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo RemoveLinkMethod = ServiceType.GetMethod("RemoveLink", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo UpdateLinkMethod = ServiceType.GetMethod("UpdateLink", BindingFlags.Instance | BindingFlags.NonPublic)!;

    // ListLinks and the production type are internal, so invoke them through reflection.
    private static readonly MethodInfo ListLinksMethod = ServiceType.GetMethod("ListLinks", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly FieldInfo BookmarksField = ServiceType.GetField("_bookmarks", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private readonly object _service = Activator.CreateInstance(ServiceType, nonPublic: true)!;

    [TestMethod]
    public void AddLink_ValidBookmark_AddsBookmarkAndReportsSuccess()
    {
        string output = InvokeAddLink("Docs", "https://example.test/docs");

        Assert.HasCount(1, Bookmarks);
        Assert.AreEqual("Docs", GetBookmarkProperty(0, "Name"));
        Assert.AreEqual("https://example.test/docs", GetBookmarkProperty(0, "Url"));
        Assert.AreEqual("Bookmark successfully added!" + Environment.NewLine, output);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankName_DoesNotAddBookmarkAndReportsError(string? name)
    {
        string output = InvokeAddLink(name, "https://example.test/docs");

        Assert.IsEmpty(Bookmarks);
        Assert.AreEqual(
            "the 'name' for the link is not provided. The expected syntax is:" + Environment.NewLine +
            "bookmarkr link add --name <name> --url <url>" + Environment.NewLine,
            output);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" \t")]
    public void AddLink_BlankUrl_DoesNotAddBookmarkAndReportsError(string? url)
    {
        string output = InvokeAddLink("Docs", url);

        Assert.IsEmpty(Bookmarks);
        Assert.AreEqual(
            "the 'url' for the link is not provided. The expected syntax is:" + Environment.NewLine +
            "bookmarkr link add --name <name> --url <url>" + Environment.NewLine,
            output);
    }

    [TestMethod]
    public void AddLink_DuplicateNameIgnoringCase_PreservesBookmarkAndReportsWarning()
    {
        _ = InvokeAddLink("Docs", "https://example.test/original");

        string output = InvokeAddLink("dOcS", "https://example.test/replacement");

        Assert.HasCount(1, Bookmarks);
        Assert.AreEqual("Docs", GetBookmarkProperty(0, "Name"));
        Assert.AreEqual("https://example.test/original", GetBookmarkProperty(0, "Url"));
        Assert.AreEqual(
            "A link with the name 'dOcS' already exists. It will not be added" + Environment.NewLine +
            "To update the existing link, use the command: bookmarkr link update --name dOcS --url https://example.test/replacement" + Environment.NewLine,
            output);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" 	")]
    public void RemoveLink_BlankName_DoesNotRemoveBookmarkAndReportsError(string? name)
    {
        _ = InvokeAddLink("Docs", "https://example.test/docs");

        string output = InvokeRemoveLink(name);

        Assert.HasCount(1, Bookmarks);
        Assert.AreEqual("Docs", GetBookmarkProperty(0, "Name"));
        Assert.AreEqual(
            "The 'name' for the link is not provided." + Environment.NewLine +
            "To remove the existing link, use the command: bookmarkr link remove --name <name>" + Environment.NewLine,
            output);
    }

    [TestMethod]
    public void RemoveLink_MissingName_PreservesBookmarksAndReportsWarning()
    {
        _ = InvokeAddLink("Docs", "https://example.test/docs");

        string output = InvokeRemoveLink("Missing");

        Assert.HasCount(1, Bookmarks);
        Assert.AreEqual("Docs", GetBookmarkProperty(0, "Name"));
        Assert.AreEqual(
            "No link with the name 'Missing' exists. No link was removed." + Environment.NewLine,
            output);
    }

    [TestMethod]
    public void RemoveLink_ExistingNameIgnoringCase_RemovesBookmarkAndReportsSuccess()
    {
        _ = InvokeAddLink("Docs", "https://example.test/docs");

        string output = InvokeRemoveLink("dOcS");

        Assert.IsEmpty(Bookmarks);
        Assert.AreEqual("Bookmark successfully removed!" + Environment.NewLine, output);
    }

    [TestMethod]
    public void AddLink_ShowSuccessMessageFalse_DoesNotReportSuccess()
    {
        string output = InvokeAddLink("Docs", "https://example.test/docs", false);

        Assert.HasCount(1, Bookmarks);
        Assert.AreEqual("Docs", GetBookmarkProperty(0, "Name"));
        Assert.AreEqual("https://example.test/docs", GetBookmarkProperty(0, "Url"));
        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    public void RemoveLink_ShowSuccessMessageFalse_DoesNotReportSuccess()
    {
        _ = InvokeAddLink("Docs", "https://example.test/docs");

        string output = InvokeRemoveLink("Docs", false);

        Assert.IsEmpty(Bookmarks);
        Assert.AreEqual(string.Empty, output);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" 	")]
    public void UpdateLink_BlankName_PreservesBookmarksAndReportsError(string? name)
    {
        _ = InvokeAddLink("Docs", "https://example.test/original");

        string output = InvokeUpdateLink(name, "https://example.test/replacement");

        Assert.HasCount(1, Bookmarks);
        Assert.AreEqual("Docs", GetBookmarkProperty(0, "Name"));
        Assert.AreEqual("https://example.test/original", GetBookmarkProperty(0, "Url"));
        Assert.AreEqual(
            "The 'name' for the link is not provided." + Environment.NewLine +
            "To update the existing link, use the command: bookmarkr link update --name <name> --url <url>" + Environment.NewLine,
            output);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" 	")]
    public void UpdateLink_BlankUrl_PreservesBookmarksAndReportsError(string? url)
    {
        _ = InvokeAddLink("Docs", "https://example.test/original");

        string output = InvokeUpdateLink("Docs", url);

        Assert.HasCount(1, Bookmarks);
        Assert.AreEqual("Docs", GetBookmarkProperty(0, "Name"));
        Assert.AreEqual("https://example.test/original", GetBookmarkProperty(0, "Url"));
        Assert.AreEqual(
            "The 'url' for the link is not provided." + Environment.NewLine +
            "To update the existing link, use the command: bookmarkr link update --name <name> --url <url>" + Environment.NewLine,
            output);
    }

    [TestMethod]
    public void UpdateLink_MissingName_PreservesBookmarksAndReportsError()
    {
        _ = InvokeAddLink("Docs", "https://example.test/original");

        string output = InvokeUpdateLink("Missing", "https://example.test/replacement");

        Assert.HasCount(1, Bookmarks);
        Assert.AreEqual("Docs", GetBookmarkProperty(0, "Name"));
        Assert.AreEqual("https://example.test/original", GetBookmarkProperty(0, "Url"));
        Assert.AreEqual(
            "The 'name' to be updated cannot be found." + Environment.NewLine +
            "You must use the 'add' command." + Environment.NewLine,
            output);
    }

    [TestMethod]
    public void UpdateLink_ExistingNameIgnoringCase_ReplacesUrlAndReportsSuccess()
    {
        _ = InvokeAddLink("Docs", "https://example.test/original");

        string output = InvokeUpdateLink("dOcS", "https://example.test/replacement");

        Assert.HasCount(1, Bookmarks);
        Assert.AreEqual("dOcS", GetBookmarkProperty(0, "Name"));
        Assert.AreEqual("https://example.test/replacement", GetBookmarkProperty(0, "Url"));
        Assert.AreEqual("Bookmark successfully updated!" + Environment.NewLine, output);
    }

    /// <summary>Verifies that listing an empty bookmark collection reports a warning.</summary>
    [TestMethod]
    public void ListLinks_NoBookmarks_PrintsWarning()
    {
        string output = InvokeListLinks();

        Assert.IsEmpty(Bookmarks);
        Assert.AreEqual("No bookmarks have been added yet." + Environment.NewLine, output);
    }

    /// <summary>Verifies that list output preserves bookmark insertion order.</summary>
    [TestMethod]
    public void ListLinks_WithBookmarks_PrintsNameAndUrlInInsertionOrder()
    {
        _ = InvokeAddLink("Docs", "https://example.test/docs");
        _ = InvokeAddLink("Other", "https://example.test/other");

        string output = InvokeListLinks();

        Assert.AreEqual(
            "# Docs" + Environment.NewLine +
            "https://example.test/docs" + Environment.NewLine +
            "# Other" + Environment.NewLine +
            "https://example.test/other" + Environment.NewLine,
            output);
    }

    private IList Bookmarks => (IList)BookmarksField.GetValue(_service)!;

    private object? GetBookmarkProperty(int index, string propertyName)
    {
        return Bookmarks[index]!.GetType().GetProperty(propertyName)!.GetValue(Bookmarks[index]);
    }

    // Capture console output so the internal ListLinks method can be asserted directly.
    private string InvokeListLinks()
    {
        TextWriter originalOutput = Console.Out;
        using StringWriter output = new();
        Console.SetOut(output);
        try
        {
            _ = ListLinksMethod.Invoke(_service, null);
            return output.ToString();
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }

    private string InvokeRemoveLink(string? name, bool showSuccessMessage = true)
    {
        TextWriter originalOutput = Console.Out;
        using StringWriter output = new();
        Console.SetOut(output);

        try
        {
            _ = RemoveLinkMethod.Invoke(_service, [name, showSuccessMessage]);
            return output.ToString();
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }

    private string InvokeUpdateLink(string? name, string? url)
    {
        TextWriter originalOutput = Console.Out;
        using StringWriter output = new();
        Console.SetOut(output);

        try
        {
            _ = UpdateLinkMethod.Invoke(_service, [name, url]);
            return output.ToString();
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }
    private string InvokeAddLink(string? name, string? url, bool showSuccessMessage = true)
    {
        TextWriter originalOutput = Console.Out;
        using StringWriter output = new();
        Console.SetOut(output);

        try
        {
            _ = AddLinkMethod.Invoke(_service, [name, url, showSuccessMessage]);
            return output.ToString();
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }
}