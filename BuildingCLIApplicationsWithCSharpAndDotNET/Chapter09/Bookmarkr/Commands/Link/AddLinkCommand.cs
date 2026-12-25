using Bookmarkr.Options;
using Bookmarkr.Services.BookmarkService;
using System.CommandLine;
using System.CommandLine.Parsing;

namespace Bookmarkr.Commands.Link;

/// <summary>Defines the command that adds one or more bookmark links.</summary>
internal class AddLinkCommand : Command
{
    private readonly IBookmarkService _bookmarkService;
    private readonly NameOption _nameOption = new();
    private readonly UrlOption _urlOption = new();
    private readonly CategoryOption _categoryOption = new();

    /// <summary>Creates and registers the bookmark-add command.</summary>
    /// <param name="bookmarkService">The service used to add bookmarks.</param>
    /// <param name="addToCommand">The command that receives this subcommand.</param>
    public AddLinkCommand(IBookmarkService bookmarkService, Command addToCommand) : base("add", "Add a new bookmark link")
    {
        _bookmarkService = bookmarkService;
        Add(_nameOption);
        Add(_urlOption);
        Add(_categoryOption);
        Validators.Add(ValidateBookmarkBatch);
        SetAction(OnAddLinkCommand);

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
    private void OnAddLinkCommand(ParseResult result)
    {
        string[] names = result.GetRequiredValue(_nameOption);
        string[] urls = result.GetRequiredValue(_urlOption);
        string[] categories = result.GetValue(_categoryOption) ?? ["No category"];

        for (int i = 0; i < names.Length; i++)
        {
            _bookmarkService.AddLink(names[i], urls[i], categories.Length == 1 ? categories[0] : categories[i]);
            if (names.Length > 1)
            {
                Console.WriteLine(i + 1);
            }
        }
    }


}
