using Bookmarkr09.Options;
using Bookmarkr09.Services.BookmarkService;
using System.CommandLine;
using System.CommandLine.Parsing;

namespace Bookmarkr09.Commands;

/// <summary>Defines the command that updates one or more existing bookmark links.</summary>
internal class UpdateLinkCommand : Command
{
    private readonly IBookmarkService _bookmarkService;
    private readonly NameOption _nameOption = new();
    private readonly UrlOption _urlOption = new();
    private readonly CategoryOption _categoryOption = new();
    private readonly CategoryChangeOption _categoryChangeOption;

    /// <summary>Creates and registers the bookmark-update command.</summary>
    /// <param name="bookmarkService">The service used to update bookmarks.</param>
    /// <param name="addTo">The command that receives this subcommand.</param>
    public UpdateLinkCommand(IBookmarkService bookmarkService, Command addTo) : base("update", "Update an existing bookmark link")
    {
        _bookmarkService = bookmarkService;
        _categoryChangeOption = new(_bookmarkService);

        Add(_nameOption);
        Add(_urlOption);
        Add(_categoryOption);
        Validators.Add(ValidateBookmarkBatch);
        SetAction(OnUpdateLinkCommand);
        addTo.Subcommands.Add(this);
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


    /// <summary>Handles updating bookmarks using values from the parsed command line.</summary>
    /// <param name="result">The parsed update-command result.</param>
    private void OnUpdateLinkCommand(ParseResult result)
    {
        string[] names = result.GetRequiredValue(_nameOption);
        string[] urls = result.GetRequiredValue(_urlOption);
        string[] categories = result.GetValue(_categoryOption) ?? ["No category"];
        for (int i = 0; i < names.Length; i++)
        {
            // A shared category applies to every item; otherwise categories are paired by index.
            string category = categories.Length == 1 ? categories[0] : categories[i];
            _bookmarkService.UpdateLink(names[i], urls[i], category);
        }
    }

}
