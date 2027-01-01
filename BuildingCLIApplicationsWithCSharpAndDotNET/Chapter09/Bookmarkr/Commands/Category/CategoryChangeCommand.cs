using Bookmarkr09;
using Bookmarkr09.Options;
using Bookmarkr09.Services.BookmarkService;
using Spectre.Console;
using System.CommandLine;

namespace Bookmarkr09.Commands.Category;

/// <summary>Defines the command that moves a bookmark to a different category.</summary>
internal class CategoryChangeCommand : Command
{
    private readonly IBookmarkService _bookmarkService;
    private readonly CategoryChangeOption _categoryChangeOption;

    /// <summary>Creates and registers the category-change command.</summary>
    /// <param name="bookmarkService">The service used to change bookmark categories.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    public CategoryChangeCommand(IBookmarkService bookmarkService, Command addTo) : base("change", "Change category of the bookmark with the given name")
    {
        _bookmarkService = bookmarkService;
        _categoryChangeOption = new(_bookmarkService);
        Add(_categoryChangeOption);
        SetAction(OnCategoryCommand);
        addTo.Subcommands.Add(this);
    }


    /// <summary>Handles changing a bookmark's category through an interactive prompt.</summary>
    /// <param name="result">The parsed category command result.</param>
    private void OnCategoryCommand(ParseResult result)
    {
        string[]? categoryChangeOptionValue = result.GetValue(_categoryChangeOption);
        if (categoryChangeOptionValue is null or not { Length: 1 })
        {
            Helper.ShowErrorMessage(["The 'category' command requires exactly one bookmark name."]);
            return;
        }

        string targetName = result.GetValue(_categoryChangeOption)![0];
        Bookmark? targetBookmark = _bookmarkService.GetBookmarkByName(targetName);
        if (targetBookmark is null)
        {
            Helper.ShowErrorMessage([$"The bookmark name, '{targetName}', cannot be found."]);
            return;
        }

        string[] choices = [.. _bookmarkService.GetCategories()];
        string newCategory = AnsiConsole.Prompt(new SelectionPrompt<string>().Title($"[blue]Select a new category for {targetName}:[/]").AddChoices(choices));
        _bookmarkService.RemoveLink(targetName, false);
        _bookmarkService.AddLink(targetName, targetBookmark.Url, newCategory, false);
    }

}
