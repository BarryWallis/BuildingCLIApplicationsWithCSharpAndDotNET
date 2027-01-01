using System.CommandLine;

namespace Bookmarkr09.Options;

/// <summary>Defines the required output-file option used for bookmark exports.</summary>
internal class OutputFileOption : Option<FileInfo>
{
    /// <summary>Creates the required option for a legal export-file name.</summary>
    public OutputFileOption() : base("--file", "-f")
    {
        Description = "The output file to which bookmarks are written";
        Required = true;
        _ = AcceptLegalFileNamesOnly();
    }
}
