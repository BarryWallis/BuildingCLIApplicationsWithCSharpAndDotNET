using Bookmarkr.Commands.Category;
using Bookmarkr.Services.BookmarkService;
using NSubstitute;
using System.CommandLine;

namespace Bookmarkr.UnitTests.Commands.Category;

/// <summary>Tests category command construction and category change behavior.</summary>
[TestClass]
public class CategoryCommandTests
{
    /// <summary>Verifies category command construction and registration.</summary>
    [TestMethod]
    public void CategoryCommand_CallingConstructor_RegisterCategoryCommand()
    {
        RootCommand rootCommand = [];

        CategoryCommand command = new(rootCommand);

        Assert.HasCount(1, rootCommand.Subcommands);
        Assert.AreSame(command, rootCommand.Subcommands[0]);
        Assert.AreEqual("category", command.Name);
    }

    /// <summary>Verifies category change command construction and registration.</summary>
    [TestMethod]
    public void CategoryChangeCommand_CallingConstructor_RegisterChangeCommand()
    {
        IBookmarkService bookmarkService = Substitute.For<IBookmarkService>();
        CategoryCommand categoryCommand = new(new RootCommand());

        CategoryChangeCommand command = new(bookmarkService, categoryCommand);

        Assert.Contains(command, categoryCommand.Subcommands);
        Assert.AreEqual("change", command.Name);
    }
}
