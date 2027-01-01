using Bookmarkr.Commands.Link;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands.Link;

/// <summary>Tests bookmark add command construction and name resolution behavior.</summary>
[TestClass]
public class LinkAddCommandTests
{
    /// <summary>Verifies add command construction and registration.</summary>
    [TestMethod]
    public void LinkAddCommand_CallingConstructor_RegisterAddCommand()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        IHttpClientFactory httpClientFactory = Substitute.For<IHttpClientFactory>();
        LinkCommand linkCommand = new(bookmarkService, new RootCommand());

        LinkAddCommand command = new(bookmarkService, httpClientFactory, linkCommand);

        Assert.Contains(command, linkCommand.Subcommands);
        Assert.AreEqual("add", command.Name);
    }

    /// <summary>Verifies a supplied name is preserved for a non-web URL.</summary>
    [TestMethod]
    public async Task GetNameAsync_WithNonWebUrl_ReturnsSuppliedName()
    {
        using HttpClient httpClient = new();

        string name = await LinkAddCommand.GetNameAsync("Example", "file:///tmp/example", httpClient);

        Assert.AreEqual("Example", name);
    }

    /// <summary>Verifies an HTTP title replaces an omitted bookmark name.</summary>
    [TestMethod]
    public async Task GetNameAsync_WithHtmlTitle_ReturnsPageTitle()
    {
        using HttpClient httpClient = new(new TitleHandler())
        {
            BaseAddress = new Uri("https://example.com")
        };

        string name = await LinkAddCommand.GetNameAsync(string.Empty, "https://example.com/", httpClient);

        Assert.AreEqual("Example Page", name);
    }

    internal sealed class TitleHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("<html><head><title>Example Page</title></head></html>")
            });
        }
    }
}
