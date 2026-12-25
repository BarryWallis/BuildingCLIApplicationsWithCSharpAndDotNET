using Bookmarkr.Services.BookmarkService;
using Serilog;
using System.CommandLine;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Bookmarkr.Commands;

internal class SyncCommand : Command
{
    private readonly IBookmarkService _service;
    private readonly IHttpClientFactory _clientFactory;
    private readonly JsonSerializerOptions jsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    private readonly string _clientName;


    public SyncCommand(IHttpClientFactory clientFactory, IBookmarkService service, Command addTo, string clientName) : base("sync", "sync local and remote bookmark stores")
    {
        _service = service;
        _clientFactory = clientFactory;
        _clientName = clientName;
        SetAction(OnSyncCommandAsync);
        addTo.Subcommands.Add(this);
    }

    private async Task OnSyncCommandAsync(ParseResult result)
    {
        IList<Bookmark> retrievedBookmarks = _service.GetBookmarks();
        string serializedRetrievedBookmarks = JsonSerializer.Serialize(retrievedBookmarks);
        StringContent content = new(serializedRetrievedBookmarks, Encoding.UTF8, "application/json");
        HttpClient client = _clientFactory.CreateClient(_clientName);
        HttpResponseMessage response = await client.PostAsync("sync", content);
        if (response.IsSuccessStatusCode)
        {
            List<Bookmark>? mergedBookmarks = await JsonSerializer.DeserializeAsync<List<Bookmark>>(await response.Content.ReadAsStreamAsync(), jsonSerializerOptions);
            _service.ClearAllBookmarks();
            _service.Import(mergedBookmarks is null ? [] : mergedBookmarks);
            Log.Information("Successfully synced bookmarks");
        }
        else
        {
            switch (response.StatusCode)
            {
                case HttpStatusCode.NotFound:
                    Log.Error("Resource not found"); break;
                case HttpStatusCode.Unauthorized:
                    Log.Error("Unauthorized access"); break;
                default:
                    string error = await response.Content.
                    ReadAsStringAsync();
                    Log.Error($"Failed to sync bookmarks | {error}");
                    break;
            }
        }
    }
}
