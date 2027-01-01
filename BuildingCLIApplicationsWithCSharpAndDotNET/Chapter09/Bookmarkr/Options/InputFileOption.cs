using System.CommandLine;

namespace Bookmarkr09.Options;

/// <summary>Defines the required existing-file option used for bookmark imports.</summary>
internal class InputFileOption : Option<FileInfo>
{
    /// <summary>Creates the required option for an existing import file.</summary>
    public InputFileOption() : base("--file", "-f")
    {
        Description = "The input file that contains the bookmarks to be imported";
        Required = true;
        _ = OptionValidation.AcceptExistingOnly(this);
    }
}