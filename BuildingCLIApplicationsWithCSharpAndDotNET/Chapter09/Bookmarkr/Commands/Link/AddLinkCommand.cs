using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Bookmarkr09.Options;
using Bookmarkr09.Services.BookmarkService;
using System.CommandLine;
using System.CommandLine.Parsing;

namespace Bookmarkr09.Commands.Link;

/// <summary>Defines the command that adds one or more bookmark links.</summary>
internal class AddLinkCommand : System.CommandLine.Command
{
    internal const string HttpClientName = "bookmarkPage";

    private readonly IBookmarkService _bookmarkService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly NameOption _nameOption = new();
    private readonly UrlOption _urlOption = new();
    private readonly CategoryOption _categoryOption = new();

    /// <summary>Creates and registers the bookmark-add command.</summary>
    /// <param name="bookmarkService">The service used to add bookmarks.</param>
    /// <param name="httpClientFactory">The factory used to create the page-title HTTP client.</param>
    /// <param name="addToCommand">The command that receives this subcommand.</param>
    public AddLinkCommand(IBookmarkService bookmarkService, IHttpClientFactory httpClientFactory, System.CommandLine.Command addToCommand) : base("add", "Add a new bookmark link")
    {
        _bookmarkService = bookmarkService;
        _httpClientFactory = httpClientFactory;
        _nameOption.Required = false;
        Add(_nameOption);
        Add(_urlOption);
        Add(_categoryOption);
        Validators.Add(ValidateBookmarkBatch);
        SetAction(OnAddLinkCommandAsync);

        addToCommand.Subcommands.Add(this);
    }


    /// <summary>Validates that each bookmark has a URL and an applicable category.</summary>
    /// <param name="result">The parsed command result containing the batch options.</param>
    private void ValidateBookmarkBatch(CommandResult result)
    {
        string[]? names = result.GetValue(_nameOption);
        string[]? urls = result.GetValue(_urlOption);
        string[]? categories = result.GetValue(_categoryOption);

        if (names is not null && urls is not null && names.Length != urls.Length)
        {
            result.AddError("Provide the same number of names and URLs.");
        }

        if (names is not null && result.GetResult(_categoryOption) is { Implicit: false } &&
            categories is not null && categories.Length != 1 && categories.Length != names.Length)
        {
            result.AddError("Provide one category or the same number of categories as names.");
        }
    }


    /// <summary>Handles adding bookmarks using values from the parsed command line.</summary>
    /// <param name="result">The parsed add-command result.</param>
    private async Task OnAddLinkCommandAsync(ParseResult result)
    {
        string[] names = result.GetRequiredValue(_nameOption);
        string[] urls = result.GetRequiredValue(_urlOption);
        string[] categories = result.GetValue(_categoryOption) ?? ["No category"];

        using HttpClient httpClient = _httpClientFactory.CreateClient(HttpClientName);

        for (int i = 0; i < names.Length; i++)
        {
            // Resolve each title separately so an unavailable page does not block the remaining batch.
            names[i] = await GetNameAsync(names[i], urls[i], httpClient);
            _bookmarkService.AddLink(names[i], urls[i], categories.Length == 1 ? categories[0] : categories[i]);
        }
    }

    /// <summary>Resolves a bookmark name from a supplied name or the web page title.</summary>
    /// <param name="name">The supplied bookmark name.</param>
    /// <param name="url">The bookmark URL.</param>
    /// <param name="httpClient">The client used to retrieve a web page title.</param>
    /// <returns>The supplied name, page title, or an unnamed fallback.</returns>
    private static async Task<string> GetNameAsync(string name, string url, HttpClient httpClient)
    {
        name = string.IsNullOrWhiteSpace(name) ? "Unnamed bookmark" : name;

        // Only web URLs have HTML pages whose titles can be retrieved safely.
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
            (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            return name;
        }

        string? title;
        try
        {
            HttpResponseMessage response = await httpClient.GetAsync(url);
            string html = await response.Content.ReadAsStringAsync();
            IHtmlDocument document = new HtmlParser().ParseDocument(html);
            title = string.IsNullOrWhiteSpace(document.Title?.Trim()) ? name : document.Title?.Trim();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or UriFormatException or NotSupportedException or ObjectDisposedException)
        {
            title = name;
        }

        return title!;
    }
}
