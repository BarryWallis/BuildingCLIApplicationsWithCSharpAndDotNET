using System.Collections;
using System.Reflection;
using System.Text.Json;

namespace Bookmarkr04.Tests;

[TestClass]
[DoNotParallelize]
public sealed class BookmarkFileTests
{
    private static readonly Type ServiceType = Assembly.Load("BookMarkr").GetType("BookMarkr.BookmarkService", throwOnError: true)!;
    private static readonly MethodInfo AddLinkMethod = ServiceType.GetMethod("AddLink", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo ReadBookmarksMethod = ServiceType.GetMethod("ReadBookmarks", BindingFlags.Static | BindingFlags.NonPublic)!;
    private static readonly MethodInfo WriteBookmarksMethod = ServiceType.GetMethod("WriteBookmarks", BindingFlags.Instance | BindingFlags.NonPublic)!;

    [TestMethod]
    public void WriteAndReadBookmarks_RoundTripsAndReplacesExistingFile()
    {
        InTemporaryDirectory(() =>
        {
            object service = Activator.CreateInstance(ServiceType, nonPublic: true)!;
            _ = AddLinkMethod.Invoke(service, ["Docs", "https://example.test/docs?query=one&other=two", true]);
            _ = AddLinkMethod.Invoke(service, ["Other", "https://example.test/other", true]);
            File.WriteAllText("bookmarkr.dat", "old content that must be replaced");

            _ = WriteBookmarksMethod.Invoke(service, null);

            using JsonDocument document = JsonDocument.Parse(File.ReadAllText("bookmarkr.dat"));
            Assert.AreEqual(2, document.RootElement.GetArrayLength());
            IList result = (IList)ReadBookmarksMethod.Invoke(null, null)!;
            Assert.HasCount(2, result);
            Assert.AreEqual("Docs", GetProperty(result[0]!, "Name"));
            Assert.AreEqual("https://example.test/docs?query=one&other=two", GetProperty(result[0]!, "Url"));
            Assert.AreEqual("Other", GetProperty(result[1]!, "Name"));
            Assert.AreEqual("https://example.test/other", GetProperty(result[1]!, "Url"));
        });
    }

    [TestMethod]
    public void WriteAndReadBookmarks_EmptyList_RoundTrips()
    {
        InTemporaryDirectory(() =>
        {
            object service = Activator.CreateInstance(ServiceType, nonPublic: true)!;
            _ = WriteBookmarksMethod.Invoke(service, null);

            IList result = (IList)ReadBookmarksMethod.Invoke(null, null)!;

            Assert.IsEmpty(result);
        });
    }

    [TestMethod]
    public void ReadBookmarks_ValidFile_ReturnsBookmarksInStoredOrder()
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText(
                "bookmarkr.dat",
                "[{\"Name\":\"Docs\",\"Url\":\"https://example.test/docs\"},{\"Name\":\"Other\",\"Url\":\"https://example.test/other\"}]");

            IList result = (IList)ReadBookmarksMethod.Invoke(null, null)!;

            Assert.HasCount(2, result);
            Assert.AreEqual("Docs", GetProperty(result[0]!, "Name"));
            Assert.AreEqual("https://example.test/docs", GetProperty(result[0]!, "Url"));
            Assert.AreEqual("Other", GetProperty(result[1]!, "Name"));
            Assert.AreEqual("https://example.test/other", GetProperty(result[1]!, "Url"));
        });
    }

    [TestMethod]
    public void WriteBookmarks_EmptyList_ReplacesExistingFile()
    {
        InTemporaryDirectory(() =>
        {
            object service = Activator.CreateInstance(ServiceType, nonPublic: true)!;
            File.WriteAllText("bookmarkr.dat", "existing contents");

            _ = WriteBookmarksMethod.Invoke(service, null);

            Assert.AreEqual("[]", File.ReadAllText("bookmarkr.dat"));
            IList result = (IList)ReadBookmarksMethod.Invoke(null, null)!;
            Assert.IsEmpty(result);
        });
    }

    [TestMethod]
    public void ReadBookmarks_MissingFile_ReturnsEmptyList()
    {
        InTemporaryDirectory(() =>
        {
            IList result = (IList)ReadBookmarksMethod.Invoke(null, null)!;

            Assert.IsEmpty(result);
        });
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("null")]
    public void ReadBookmarks_InvalidFile_ReportsError(string contents)
    {
        InTemporaryDirectory(() =>
        {
            File.WriteAllText("bookmarkr.dat", contents);

            TargetInvocationException error = Assert.ThrowsExactly<TargetInvocationException>(() => ReadBookmarksMethod.Invoke(null, null));

            Assert.AreEqual(typeof(JsonException), error.InnerException?.GetType());
        });
    }

    private static object? GetProperty(object bookmark, string name)
    {
        return bookmark.GetType().GetProperty(name)!.GetValue(bookmark);
    }

    private static void InTemporaryDirectory(Action action)
    {
        string originalDirectory = Directory.GetCurrentDirectory();
        string temporaryDirectory = Path.Combine(Path.GetTempPath(), "BookmarkFileTests-" + Guid.NewGuid());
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
