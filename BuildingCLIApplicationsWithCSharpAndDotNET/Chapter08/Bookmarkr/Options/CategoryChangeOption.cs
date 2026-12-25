using Bookmarkr08.Services.BookmarkService;
using System.CommandLine;

namespace Bookmarkr08.Options;

/// <summary>Defines the option used to select bookmark names whose categories will change.</summary>
internal class CategoryChangeOption : Option<string[]>
{
    /// <summary>Creates the option for selecting the bookmark whose category will change.</summary>
    /// <param name="bookmarkService">The service supplying available category completions.</param>
    public CategoryChangeOption(IBookmarkService bookmarkService) : base("--for-name", "-fn")
    {
        Description = "Change the category of the bookmark with the given name";
        Required = true;
        AllowMultipleArgumentsPerToken = false;
        foreach (string category in bookmarkService.GetCategories())
        {
            CompletionSources.Add(category);
        }
    }
}
