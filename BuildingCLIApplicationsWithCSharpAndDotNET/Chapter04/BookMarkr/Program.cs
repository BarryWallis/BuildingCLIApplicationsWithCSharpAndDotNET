using Bookmarkr04;
using System.CommandLine;


// Both options are required; each also has a short alias.
Option<string> nameOption = new("--name", "-n")
{
    Description = "The name of the bookmark",
    Required = true
};
Option<string> urlOption = new("--url", "-u")
{
    Description = "The URL of the bookmark",
    Required = true
};

Option<bool> listOption = new("--list", "-l")
{
    Description = "List all bookmarks",
};

// Bookmarks live in this service only for the lifetime of the process.
BookmarkService service = new();

RootCommand rootCommand = CreateCommandLine(service);

// Parse the command line, invoke its selected action, and return the resulting exit code.
int exitStatus = await rootCommand.Parse(args).InvokeAsync();
service.WriteBookmarks();
return exitStatus;

/// <summary>Creates the root command and registers all bookmark subcommands.</summary>
/// <param name="service">The bookmark service used by command actions.</param>
/// <returns>The configured root command.</returns>
RootCommand CreateCommandLine(BookmarkService service)
{
    // The root action runs when no subcommand is selected.
    RootCommand rootCommand = new("Bookmarkr is a bookmark manager provided as a CLI application.")
    {
    };
    rootCommand.SetAction(OnHandleRootCommand);

    Command linkCommand = new("link", "Manage bookmark links")
    {
        listOption
    };
    rootCommand.Subcommands.Add(linkCommand);
    linkCommand.SetAction(OnHandleLinkCommand);

    Command addLinkCommand = AddLinkCommand(nameOption, urlOption);
    linkCommand.Subcommands.Add(addLinkCommand);

    Command removeLinkCommand = RemoveLinkCommand(nameOption);
    linkCommand.Subcommands.Add(removeLinkCommand);

    Command updateLinkCommand = UpdateLinkCommand(nameOption, urlOption);
    linkCommand.Subcommands.Add(updateLinkCommand);

    return rootCommand;

}

/// <summary>Handles the <c>link</c> command and validates that it has a supported action.</summary>
/// <param name="result">The parsed command result containing the link options.</param>
void OnHandleLinkCommand(ParseResult result)
{
    if (result.GetValue(listOption))
    {
        service.ListLinks();
    }
    else
    {
        Helper.ShowErrorMessage(["The 'link' command requires a subcommand or the --list option."]);
    }
}

/// <summary>Handles the root command action when no subcommand is selected.</summary>
/// <param name="result">The parsed root command result.</param>
void OnHandleRootCommand(ParseResult result) => Console.WriteLine("Hello from the root command!");

/// <summary>Handles adding a bookmark using values from the parsed command line.</summary>
/// <param name="result">The parsed add-command result.</param>
void OnHandleAddLinkCommand(ParseResult result) => service.AddLink(result.GetRequiredValue(nameOption), result.GetRequiredValue(urlOption));

/// <summary>Handles removing a bookmark using a name from the parsed command line.</summary>
/// <param name="result">The parsed remove-command result.</param>
void OnHandleRemoveLinkCommand(ParseResult result) => service.RemoveLink(result.GetRequiredValue(nameOption));

/// <summary>Handles updating a bookmark using values from the parsed command line.</summary>
/// <param name="result">The parsed update-command result.</param>
void OnHandleUpdateLinkCommand(ParseResult result) => service.UpdateLink(result.GetRequiredValue(nameOption), result.GetRequiredValue(urlOption));

/// <summary>Creates the command that adds a bookmark link.</summary>
/// <param name="nameOption">The shared option for the bookmark name.</param>
/// <param name="urlOption">The shared option for the bookmark URL.</param>
/// <returns>The configured <c>link add</c> command.</returns>
Command AddLinkCommand(Option<string> nameOption, Option<string> urlOption)
{
    // Bind the options and action to "link add", rather than to the parent command.
    Command addLinkCommand = new("add", "Add a new bookmark link")
    {
        nameOption, urlOption
    };
    addLinkCommand.SetAction(OnHandleAddLinkCommand);
    return addLinkCommand;
}

/// <summary>Creates the command that removes a bookmark link.</summary>
/// <param name="nameOption">The shared option for the bookmark name.</param>
/// <returns>The configured <c>link remove</c> command.</returns>
Command RemoveLinkCommand(Option<string> nameOption)
{
    Command removeLinkCommand = new("remove", "Remove an existing bookmark link")
    {
        nameOption
    };
    removeLinkCommand.SetAction(OnHandleRemoveLinkCommand);
    return removeLinkCommand;
}

/// <summary>Creates the command that updates a bookmark link.</summary>
/// <param name="nameOption">The shared option for the bookmark name.</param>
/// <param name="urlOption">The shared option for the replacement bookmark URL.</param>
/// <returns>The configured <c>link update</c> command.</returns>
Command UpdateLinkCommand(Option<string> nameOption, Option<string> urlOption)
{
    Command updateLinkCommand = new("update", "Update an existing bookmark link")
    {
        nameOption, urlOption
    };
    updateLinkCommand.SetAction(OnHandleUpdateLinkCommand);
    return updateLinkCommand;
}
