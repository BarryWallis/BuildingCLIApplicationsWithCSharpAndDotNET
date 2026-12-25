using System.CommandLine;

namespace Bookmarkr08.Options;

/// <summary>Defines the option for assigning one or more bookmark categories.</summary>
internal class CategoryOption : Option<string[]>
{
    /// <summary>Creates the option for assigning categories to added or updated bookmarks.</summary>
    public CategoryOption() : base("--category", "-c")
    {
        Description = "One category for all bookmarks, or one per bookmark in name order";
        Required = false;
        DefaultValueFactory = _ => ["No category"];
        Arity = ArgumentArity.OneOrMore;
        AllowMultipleArgumentsPerToken = true;

        foreach (string category in new[]
        {
            "Read later", "Tech books", "Cooking", "Social media", "No category"
        })
        {
            CompletionSources.Add(category);
        }

        _ = AcceptOnlyFromAmong("Read later", "Tech books", "Cooking", "Social media", "No category");
    }
}
