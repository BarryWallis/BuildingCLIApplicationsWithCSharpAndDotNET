using Bookmarkr08;
using Bookmarkr08.Options;
using Bookmarkr08.Services.BookmarkService;
using Spectre.Console;
using System.CommandLine;

namespace Bookmarkr08.Commands.Link;

/// <summary>Defines the command that displays details for a bookmark link.</summary>
internal class ShowLinkCommand : Command
{
    private readonly IBookmarkService _bookmarkService;
    private readonly NameOption _nameOption = new();

    /// <summary>Creates and registers the bookmark-display command.</summary>
    /// <param name="bookmarkService">The service used to find bookmarks.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    public ShowLinkCommand(IBookmarkService bookmarkService, Command addTo) : base("show", "Show details of a bookmark link")
    {
        _bookmarkService = bookmarkService;
        Add(_nameOption);
        SetAction(OnShowLinkCommand);
        addTo.Subcommands.Add(this);
    }

    /// <summary>Displays a table containing details for the requested bookmarks.</summary>
    /// <param name="result">The parsed show-command result.</param>
    private void OnShowLinkCommand(ParseResult result)
    {
        Table table = new();
        _ = table.AddColumn("Name");
        _ = table.AddColumn("URL");
        _ = table.AddColumn("Category");

        string[] names = result.GetRequiredValue(_nameOption);

        for (int i = 0; i < names.Length; i++)
        {
            Bookmark? bookmark = _bookmarkService.GetBookmarkByName(names[i]);
            if (bookmark is not null)
            {
                _ = table.AddRow(bookmark.Name, bookmark.Url, bookmark.Category);
            }
            else
            {
                Helper.ShowWarningMessage([$"Bookmark with name '{names[i]}' not found."]);
            }
        }

        AnsiConsole.Write(table);
    }
}
