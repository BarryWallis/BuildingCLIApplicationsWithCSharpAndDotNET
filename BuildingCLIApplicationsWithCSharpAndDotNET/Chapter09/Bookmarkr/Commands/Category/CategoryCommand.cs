using System.CommandLine;

namespace Bookmarkr09.Commands.Category;

/// <summary>Defines the category command group for category operations.</summary>
internal class CategoryCommand : Command
{
    /// <summary>Creates and registers the category command group.</summary>
    /// <param name="addTo">The command that receives this subcommand group.</param>
    public CategoryCommand(Command addTo) : base("category", "Change category of a bookmark")
    {
        addTo.Subcommands.Add(this);
    }
}
