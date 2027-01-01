using Bookmarkr.Options;
using Bookmarkr.Services.BookmarkService;
using System.CommandLine;

namespace Bookmarkr.Commands.Link;

/// <summary>Defines the link command group and its add, remove, show, and update subcommands.</summary>
public class LinkCommand : Command
{
    /// <summary>Creates and registers the link command and its list action.</summary>
    /// <param name="bookmarkService">The service used to list bookmarks.</param>
    /// <param name="addToCommand">The command that receives this subcommand group.</param>
    public LinkCommand(IBookmarkService bookmarkService, Command addToCommand) : base("link", "Manage bookmark links")
    {
        ListOption listOption = new();
        Add(listOption);
        SetAction(parseResult =>
        {
            if (parseResult.GetValue(listOption))
            {
                bookmarkService.ListLinks();
            }
            else
            {
                Helper.ShowErrorMessage(["The 'link' command requires a subcommand or the --list option."]);
            }
        });

        addToCommand.Subcommands.Add(this);
    }
}
