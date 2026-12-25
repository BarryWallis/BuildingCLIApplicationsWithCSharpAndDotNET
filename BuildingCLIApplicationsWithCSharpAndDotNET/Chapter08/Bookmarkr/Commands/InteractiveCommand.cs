using Bookmarkr08.Services.BookmarkService;
using Spectre.Console;
using System.CommandLine;
using System.Diagnostics;

namespace Bookmarkr08.Commands;

/// <summary>Defines the command that launches the interactive bookmark manager.</summary>
internal class InteractiveCommand : Command
{
    private readonly IBookmarkService _bookmarkService;

    /// <summary>Creates and registers the interactive bookmark command.</summary>
    /// <param name="bookmarkService">The service used by interactive operations.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    public InteractiveCommand(IBookmarkService bookmarkService, Command addTo) : base("interactive", "Run the interactive bookmark manager")
    {
        _bookmarkService = bookmarkService;
        SetAction(async (parseResult, cancellationToken) =>
        {

            await OnInteractiveCommandAsync();
        });
        addTo.Subcommands.Add(this);
    }

    /// <summary>Runs the interactive menu until the user chooses to exit.</summary>
    private async Task OnInteractiveCommandAsync()
    {
        bool isRunning = true;
        while (isRunning)
        {
            AnsiConsole.Write(new FigletText("Bookmarkr").Centered().Color(Color.SteelBlue));
            string selectedOperation = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("[blue]What do you wanna do?[/]")
                                                                                       .AddChoices(["Export bookmarks to file", "View Bookmarks", "Exit Program"]));
            switch (selectedOperation)
            {
                case "Export bookmarks to file":
                    _bookmarkService.ExportBookmarks();
                    break;
                case "View Bookmarks":
                    _bookmarkService.ViewBookmarks();
                    break;
                case "Exit Program":
                    isRunning = false;
                    break;
                default:
                    throw new UnreachableException();
            }
        }
    }
}
