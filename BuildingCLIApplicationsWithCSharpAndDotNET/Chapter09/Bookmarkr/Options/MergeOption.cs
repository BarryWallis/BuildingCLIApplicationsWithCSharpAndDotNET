using System.CommandLine;

namespace Bookmarkr09.Options;

/// <summary>Defines the option that controls whether imported and existing bookmarks are merged.</summary>
internal class MergeOption : Option<bool>
{
    /// <summary>Creates the flag that enables merging imported bookmarks.</summary>
    public MergeOption() : base("--merge", "-m")
    {
        Description = "Merge imported bookmarks with existing bookmarks";
    }
}
