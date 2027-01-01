using Bookmarkr09;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Bookmarkr09.ServiceAgents.BookmarkrSyncrServiceAgent;

/// <summary>Synchronizes bookmarks through the Bookmarkr Syncr HTTP API.</summary>
/// <param name="clientFactory">The factory used to create the named HTTP client.</param>
internal class BookmarkrSyncrServiceAgent(IHttpClientFactory clientFactory) : IBookmarkrSyncrServiceAgent
{
    private const string _syncRequest = "sync";
    private readonly IHttpClientFactory _clientFactory = clientFactory;
    private readonly JsonSerializerOptions _jsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };


    /// <summary>Posts local bookmarks to the sync endpoint and deserializes the merged response.</summary>
    /// <param name="localBookmarks">The bookmarks to submit for synchronization.</param>
    /// <returns>The merged bookmarks returned by the remote service.</returns>
    /// <exception cref="HttpRequestException">Thrown when the remote service returns an error status.</exception>
    public async Task<IList<Bookmark>> SyncBookmarksAsync(IList<Bookmark> localBookmarks)
    {
        string serializedLocalBookmarks = JsonSerializer.Serialize(localBookmarks);
        StringContent content = new(serializedLocalBookmarks, Encoding.UTF8, "application/json");
        HttpClient client = _clientFactory.CreateClient("bookmarkrSyncr");
        HttpResponseMessage response = await client.PostAsync(_syncRequest, content);

        if (response.IsSuccessStatusCode)
        {
            // Keep JSON deserialization tolerant of API property-name casing.
            List<Bookmark>? mergedBookmarks = await JsonSerializer.DeserializeAsync<List<Bookmark>>(await response.Content.ReadAsStreamAsync(), _jsonSerializerOptions);
            return mergedBookmarks!;
        }
        else
        {
            // Translate known API failures while preserving an error message for other statuses.
            switch (response.StatusCode)
            {
                case HttpStatusCode.NotFound:
                    throw new HttpRequestException($"Resource not found: {response.StatusCode}");
                case HttpStatusCode.Unauthorized:
                    throw new HttpRequestException($"Unauthorized access: {response.StatusCode}");
                default:
                    string error = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Failed to sync bookmarks: {response.StatusCode} | {error}");
            }
        }
    }
}
