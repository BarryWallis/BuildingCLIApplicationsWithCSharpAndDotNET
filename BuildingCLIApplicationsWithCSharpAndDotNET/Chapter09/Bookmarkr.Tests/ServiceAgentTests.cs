using System.Collections;
using System.Net;
using System.Reflection;
using System.Text;

namespace Bookmarkr09.Tests;

/// <summary>Verifies the bookmark synchronization HTTP service agent behavior.</summary>
[TestClass]
[DoNotParallelize]
public sealed class ServiceAgentTests
{
    private static readonly Assembly Application = Assembly.Load("Bookmarkr");

    /// <summary>Verifies synchronization posts local bookmarks and deserializes merged bookmarks.</summary>
    [TestMethod]
    public async Task SyncBookmarksAsync_Success_PostsBookmarksAndReturnsMergedBookmarks()
    {
        const string responseJson = "[{\"Name\":\"Merged\",\"Url\":\"https://example.test/merged\",\"Category\":\"Reading\"}]";
        StubHandler handler = new(HttpStatusCode.OK, responseJson);
        object agent = CreateAgent(handler);
        IList localBookmarks = CreateLocalBookmarks();

        IList? result = await InvokeSyncAsync(agent, localBookmarks);

        Assert.IsNotNull(handler.Request);
        Assert.AreEqual(HttpMethod.Post, handler.Request!.Method);
        Assert.AreEqual("/sync", handler.Request.RequestUri!.AbsolutePath);
        Assert.AreEqual("application/json", handler.Request.Content!.Headers.ContentType!.MediaType);
        Assert.Contains("Local", handler.RequestBody);
        Assert.IsNotNull(result);
        Assert.HasCount(1, result);

        object bookmark = result[0]!;
        Assert.AreEqual("Merged", bookmark.GetType().GetProperty("Name")!.GetValue(bookmark));
        Assert.AreEqual("https://example.test/merged", bookmark.GetType().GetProperty("Url")!.GetValue(bookmark));
        Assert.AreEqual("Reading", bookmark.GetType().GetProperty("Category")!.GetValue(bookmark));
    }

    /// <summary>Verifies synchronization exposes the API status code in expected HTTP exceptions.</summary>
    [TestMethod]
    [DataRow(HttpStatusCode.NotFound, "Resource not found")]
    [DataRow(HttpStatusCode.Unauthorized, "Unauthorized access")]
    [DataRow(HttpStatusCode.BadGateway, "Failed to sync bookmarks")]
    public async Task SyncBookmarksAsync_ErrorStatus_ThrowsHttpRequestException(HttpStatusCode statusCode, string expectedMessage)
    {
        StubHandler handler = new(statusCode, "service failure");
        object agent = CreateAgent(handler);
        IList localBookmarks = CreateLocalBookmarks();

        HttpRequestException exception = await Assert.ThrowsExactlyAsync<HttpRequestException>(async () =>
        {
            _ = await InvokeSyncAsync(agent, localBookmarks);
        });

        Assert.Contains(expectedMessage, exception.Message);
    }

    /// <summary>Creates the service agent with an HTTP client backed by the supplied handler.</summary>
    private static object CreateAgent(HttpMessageHandler handler)
    {
        HttpClient client = new(handler)
        {
            BaseAddress = new Uri("https://bookmarkrsyncr-api.azurewebsites.net")
        };
        StubHttpClientFactory factory = new(client);
        Type agentType = Application.GetType("Bookmarkr.ServiceAgents.BookmarkrSyncrServiceAgent.BookmarkrSyncrServiceAgent", throwOnError: true)!;
        return Activator.CreateInstance(agentType, factory)!;
    }

    /// <summary>Creates a local bookmark collection for synchronization.</summary>
    private static IList CreateLocalBookmarks()
    {
        Type bookmarkType = Application.GetType("Bookmarkr.Bookmark", throwOnError: true)!;
        object bookmark = Activator.CreateInstance(bookmarkType, "Local", "https://example.test/local", "Work")!;
        IList bookmarks = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(bookmarkType))!;
        _ = bookmarks.Add(bookmark);
        return bookmarks;
    }

    /// <summary>Invokes the service-agent sync method and returns its bookmark collection.</summary>
    private static async Task<IList?> InvokeSyncAsync(object agent, IList localBookmarks)
    {
        MethodInfo method = agent.GetType().GetMethod("SyncBookmarksAsync")!;
        Task task = (Task)method.Invoke(agent, [localBookmarks])!;
        await task;
        return task.GetType().GetProperty("Result")!.GetValue(task) as IList;
    }

    /// <summary>Provides the named HTTP client used by the service agent.</summary>
    private sealed class StubHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    /// <summary>Captures requests and supplies a configured HTTP response.</summary>
    private sealed class StubHandler(HttpStatusCode statusCode, string responseJson) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string RequestBody { get; private set; } = string.Empty;

        /// <summary>Captures the outgoing request and returns the configured response.</summary>
        /// <param name="request">The outgoing synchronization request.</param>
        /// <param name="cancellationToken">The token used to cancel the response operation.</param>
        /// <returns>The configured HTTP response.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
            };
        }
    }
}
