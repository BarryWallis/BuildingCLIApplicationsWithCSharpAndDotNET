using System.CommandLine;

namespace Bookmarkr09.Options;

/// <summary>Defines the option that requests a bookmark list.</summary>
internal class ListOption : Option<bool>
{
    /// <summary>Creates the flag that requests listing all bookmarks.</summary>
    public ListOption() : base("--list", "-l")
    {
        Description = "List all bookmarks";
    }
}
