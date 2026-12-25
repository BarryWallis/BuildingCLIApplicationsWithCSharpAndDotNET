using Bookmarkr08.Options;
using Bookmarkr08.Services.BookmarkService;
using System.CommandLine;

namespace Bookmarkr08.Commands.Link;

/// <summary>Defines the command that removes an existing bookmark link.</summary>
internal class RemoveLinkCommand : Command
{
    private readonly IBookmarkService _bookmarkService;

    /// <summary>Creates and registers the bookmark-removal command.</summary>
    /// <param name="bookmarkService">The service used to remove bookmarks.</param>
    /// <param name="addToCommand">The command that receives this subcommand.</param>
    public RemoveLinkCommand(IBookmarkService bookmarkService, Command addToCommand) : base("remove", "Remove an existing bookmark link")
    {
        NameOption nameOption = new();
        _bookmarkService = bookmarkService;
        Add(nameOption);
        SetAction(result =>
        {
            foreach (string name in result.GetRequiredValue(nameOption))
            {
                _bookmarkService.RemoveLink(name);
            }
        });
        addToCommand.Subcommands.Add(this);
    }
}
