using Bookmarkr07;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Spectre.Console;
using System.CommandLine;
using System.CommandLine.Parsing;
using System.Diagnostics;
using System.Security;
using System.Text.Json;

FreeSerilogLoggerOnShutdown();


HostApplicationBuilder builder = Host.CreateApplicationBuilder();
builder.Services.AddSingleton<BookmarkService>()
                .AddSerilog((config) =>
                {
                    IConfigurationRoot configuration = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory())
                                                                                 .AddJsonFile("appsettings.json")
                                                                                 .Build();
                    _ = config.ReadFrom.Configuration(configuration);
                });

using IHost host = builder.Build();
BookmarkService bookmarkService = host.Services.GetRequiredService<BookmarkService>();

// Names and URLs are paired by position when multiple bookmarks are supplied.
Option<string[]> nameOption = new("--name", "-n")
{
    Description = "One or more bookmark names, in URL order",
    Required = true,
    Arity = ArgumentArity.OneOrMore,
    AllowMultipleArgumentsPerToken = true,
    Validators =
    {
        result =>
        {
            foreach (Token token in result.Tokens)
            {
                if (string.IsNullOrWhiteSpace(token.Value))
                {
                    result.AddError("Bookmark names must not be blank.");
                    break;
                }
            }
        }
    }
};

Option<string[]> urlOption = new("--url", "-u")
{
    Description = "One or more bookmark URLs, in name order",
    Required = true,
    Arity = ArgumentArity.OneOrMore,
    AllowMultipleArgumentsPerToken = true,
    Validators =
    {
        result =>
        {
            foreach (Token token in result.Tokens)
            {
                if (string.IsNullOrWhiteSpace(token.Value))
                {
                    result.AddError("The 'url' option is required.");
                    break;
                }
                else if (!Uri.TryCreate(token.Value, UriKind.Absolute, out _))
                {
                    result.AddError($"Invalid URL: {token.Value}");
                    break;
                }
            }
        }
    }
};

Option<bool> listOption = new("--list", "-l")
{
    Description = "List all bookmarks",
};

Option<string[]> categoryOption = new("--category", "-c")
{
    Description = "One category for all bookmarks, or one per bookmark in name order",
    Required = false,
    DefaultValueFactory = _ => ["No category"],
    Arity = ArgumentArity.OneOrMore,
    AllowMultipleArgumentsPerToken = true,
    CompletionSources = { "Read later", "Tech books", "Cooking", "Social media", "No category" }
};
categoryOption.AcceptOnlyFromAmong("Read later", "Tech books", "Cooking", "Social media", "No category");

Option<FileInfo> outputFileOption = new("--file", "-f")
{
    Description = "The output file to which bookmarks are written",
    Required = true,
};
outputFileOption.AcceptLegalFilePathsOnly();

Option<FileInfo> inputFileOption = new("--file", "-f")
{
    Required = true,
    Description = "The input file that contains the bookmarks to be imported"
};
//inputFileOption.AcceptLegalFilePathsOnly();
inputFileOption.AcceptExistingOnly();

Option<bool> mergeOption = new("--merge", "-m")
{
    Description = "Merge imported bookmarks with existing bookmarks",
};

string[] categories = [.. bookmarkService.GetCategories()];
Option<string[]> categoryChangeOption = new("--for-name", "-fn")
{
    Description = "Change the category of the bookmark with the given name",
    Required = true,
    AllowMultipleArgumentsPerToken = false
};
foreach (string category in categories)
{
    categoryChangeOption.CompletionSources.Add(category);
}
RootCommand rootCommand = CreateCommandLine(bookmarkService);

// Parse the command line, invoke its selected action, and return the resulting exit code.
int exitStatus = await rootCommand.Parse(args).InvokeAsync();
return exitStatus;

/// <summary>Creates the root command and registers all bookmark subcommands.</summary>
/// <param name="service">The bookmark bookmarkService used by command actions.</param>
/// <returns>The configured root command.</returns>
RootCommand CreateCommandLine(BookmarkService service)
{
    // The root action runs when no subcommand is selected.
    RootCommand rootCommand = [with("Bookmarkr is a bookmark manager provided as a CLI application.")];
    rootCommand.SetAction(OnHandleRootCommand);

    Command linkCommand = new("link", "Manage bookmark links")
    {
        listOption
    };
    rootCommand.Subcommands.Add(linkCommand);
    linkCommand.SetAction(OnHandleLinkCommand);

    Command addLinkCommand = AddLinkCommand(nameOption, urlOption, categoryOption);
    linkCommand.Subcommands.Add(addLinkCommand);

    Command removeLinkCommand = RemoveLinkCommand(nameOption);
    linkCommand.Subcommands.Add(removeLinkCommand);

    Command updateLinkCommand = UpdateLinkCommand(nameOption, urlOption, categoryOption);
    linkCommand.Subcommands.Add(updateLinkCommand);

    Command showLinkCommand = ShowLinkCommand(nameOption);
    linkCommand.Subcommands.Add(showLinkCommand);

    Command exportCommand = AddExportCommand(outputFileOption);
    rootCommand.Subcommands.Add(exportCommand);

    Command importCommand = AddImportCommand(inputFileOption, mergeOption);
    rootCommand.Subcommands.Add(importCommand);

    Command interactiveCommand = AddInteractiveCommand();
    rootCommand.Subcommands.Add(interactiveCommand);

    Command categoryCommand = new("category", "Change category of a bookmark");
    rootCommand.Subcommands.Add(categoryCommand);
    Command categoryChangeCommand = AddCategoryChangeCommand(categoryChangeOption);
    categoryCommand.Subcommands.Add(categoryChangeCommand);


    return rootCommand;

}

/// <summary>Creates the command that changes a bookmark's category.</summary>
/// <param name="categoryChangeOption">The option containing the bookmark name.</param>
/// <returns>The configured <c>category change</c> command.</returns>
Command AddCategoryChangeCommand(Option<string[]> categoryChangeOption)
{
    Command categoryCommand = new("change", "Change category of the bookmark with the given name")
    {
        categoryChangeOption
    };
    categoryCommand.SetAction(OnHandleCategoryCommand);
    return categoryCommand;
}

/// <summary>Handles changing a bookmark's category through an interactive prompt.</summary>
/// <param name="result">The parsed category command result.</param>
void OnHandleCategoryCommand(ParseResult result)
{
    if (result.GetValue(categoryChangeOption) is null or not { Length: 1 })
    {
        Helper.ShowErrorMessage(["The 'category' command requires exactly one bookmark name."]);
        return;
    }

    string targetName = result.GetValue(categoryChangeOption)![0];
    Bookmark? targetBookmark = bookmarkService.GetBookmarkByName(targetName);
    if (targetBookmark is null)
    {
        Helper.ShowErrorMessage([$"The bookmark name, '{targetName}', cannot be found."]);
        return;
    }

    string[] choices = [.. bookmarkService.GetCategories()];
    string newCategory = AnsiConsole.Prompt(new SelectionPrompt<string>().Title($"[blue]Select a new category for {targetName}:[/]").AddChoices(choices));
    bookmarkService.RemoveLink(targetName, false);
    bookmarkService.AddLink(targetName, targetBookmark.Url, newCategory, false);

}

/// <summary>Creates the command that shows details for named bookmarks.</summary>
/// <param name="nameOption">The shared option containing bookmark names.</param>
/// <returns>The configured <c>link show</c> command.</returns>
Command ShowLinkCommand(Option<string[]> nameOption)
{
    Command showLinkCommand = new("show", "Show details of a bookmark link")
    {
        nameOption
    };
    showLinkCommand.SetAction(OnHandleShowLinkCommand);
    return showLinkCommand;
}

/// <summary>Displays a table containing details for the requested bookmarks.</summary>
/// <param name="result">The parsed show-command result.</param>
void OnHandleShowLinkCommand(ParseResult result)
{
    Table table = new();
    _ = table.AddColumn("Name");
    _ = table.AddColumn("URL");
    _ = table.AddColumn("Category");

    string[] names = result.GetRequiredValue(nameOption);

    for (int i = 0; i < names.Length; i++)
    {
        Bookmark? bookmark = bookmarkService.GetBookmarkByName(names[i]);
        if (bookmark is not null)
        {
            _ = table.AddRow(bookmark.Name, bookmark.Url, bookmark.Category);
        }
        else
        {
            Helper.ShowWarningMessage([$"Bookmark with name '{names[i]}' not found."]);
        }
    }

    AnsiConsole.Write(table);

}

/// <summary>Creates the command that starts the interactive bookmark menu.</summary>
/// <returns>The configured <c>interactive</c> command.</returns>
Command AddInteractiveCommand()
{
    Command interactiveCommand = new("interactive", "Manage bookmarks interactively");
    interactiveCommand.SetAction(OnHandleInteractiveCommand);
    return interactiveCommand;
}

/// <summary>Runs the interactive menu until the user chooses to exit.</summary>
/// <param name="result">The parsed interactive-command result.</param>
void OnHandleInteractiveCommand(ParseResult result)
{
    bool isRunning = true;
    while (isRunning)
    {
        AnsiConsole.Write(new FigletText("Bookmarkr").Centered().Color(Color.SteelBlue));
        string selectedOperation = AnsiConsole.Prompt(new SelectionPrompt<string>().Title("[blue]What do you wanna do?[/]")
                                                                                   .AddChoices(["Export bookmarks to file", "View Bookmarks", "Exit Program"]));
        switch (selectedOperation)
        {
            case "Export bookmarks to file":
                ExportBookmarks();
                break;
            case "View Bookmarks":
                ViewBookmarks();
                break;
            case "Exit Program":
                isRunning = false;
                break;
            default:
                throw new UnreachableException();
        }
    }
}

/// <summary>Displays the available bookmarks grouped in a Spectre.Console tree.</summary>
void ViewBookmarks()
{
    // Create the tree
    Tree root = new("Bookmarks");

    // Add some nodes
    TreeNode techBooksCategory = root.AddNode("[yellow]Tech Books[/]");
    TreeNode carsCategory = root.AddNode("[yellow]Cars[/]");
    TreeNode socialMediaCategory = root.AddNode("[yellow]Social Media[/]");
    TreeNode cookingCategory = root.AddNode("[yellow]Cooking[/]");

    // add bookmarks for the Tech Book category
    IList<Bookmark> techBooks = host.Services.GetRequiredService<BookmarkService>().GetBookmarksByCategory("Tech Books");
    foreach (Bookmark techBook in techBooks)
    {
        _ = techBooksCategory.AddNode($"{techBook.Name} | {techBook.Url}");
    }

    // Add bookmarks for the Cars category
    IList<Bookmark> cars = host.Services.GetRequiredService<BookmarkService>().GetBookmarksByCategory("Cars");
    foreach (Bookmark car in cars)
    {
        _ = carsCategory.AddNode($"{car.Name} | {car.Url}");
    }

    // Add bookmarks for the Social Media category
    IList<Bookmark> socialMedias = host.Services.GetRequiredService<BookmarkService>().GetBookmarksByCategory("Social Media");
    foreach (Bookmark socialMedia in socialMedias)
    {
        _ = socialMediaCategory.AddNode($"{socialMedia.Name} | {socialMedia.Url}");
    }

    // Add bookmarks for the Cooking category
    IList<Bookmark> cookings = host.Services.GetRequiredService<BookmarkService>().GetBookmarksByCategory("Cooking");
    foreach (Bookmark cooking in cookings)
    {
        _ = cookingCategory.AddNode($"{cooking.Name} | {cooking.Url}");
    }

    // Render the tree
    AnsiConsole.Write(root);
}

/// <summary>Exports all bookmarks from the interactive menu to a JSON lines file.</summary>
void ExportBookmarks()
{
    // Ask for the outputFilePath
    string outputFilePath = AnsiConsole.Prompt(new TextPrompt<string>("Please provide the output file name (default: 'bookmarks.json')").DefaultValue("bookmarks.json"));

    // Export the bookmarks to the specified file, while showing progress.
    AnsiConsole.Progress()
               .AutoRefresh(true)       // Turns on auto refresh
               .AutoClear(false)        // Avoids removing the task list when completed
               .HideCompleted(false)    // Avoids hiding tasks as they are completed
               .Columns([new TaskDescriptionColumn(),    // Shows the task description
                         new ProgressBarColumn(),        // Shows the progress bar
                         new PercentageColumn(),         // Shows the current percentage
                         new RemainingTimeColumn(),      // Shows the remaining time
                         new SpinnerColumn(),            // Shows the spinner, indicating that the operation is ongoing
                        ])
               .Start(context =>
               {
                   // Get the list of all bookmarks
                   IList<Bookmark> bookmarks = host.Services.GetRequiredService<BookmarkService>().GetBookmarks();

                   // Export the bookmarks to the file
                   // 1. Create the task
                   ProgressTask? task = context.AddTask("[yellow]exporting all bookmarks to file...[/]");

                   // 2. Set the total steps for the progress bar
                   task.MaxValue = bookmarks.Count;

                   // 3. Open the file for writing
                   using StreamWriter writer = new(outputFilePath);
                   while (!context.IsFinished)
                   {
                       foreach (Bookmark bookmark in bookmarks)
                       {
                           // 3.1. Serialize the current bookmark as JSON and write it to the file asynchronously
                           writer.WriteLine(JsonSerializer.Serialize(bookmark));

                           // 3.2. Increment the progress bar
                           task.Increment(1);

                           // 3.3. Slow down the process so we can see the progress (since this operation is not that much time-consuming)
                           Thread.Sleep(1500);
                       }
                   }
               });
    AnsiConsole.MarkupLine("[green]All bookmarks have been successfully exported![/]");
}

/// <summary>Creates the command that imports bookmarks from a JSON file.</summary>
/// <param name="inputfileOption">The required option that specifies the import file.</param>
Command AddImportCommand(Option<FileInfo> inputFileOption, Option<bool> mergeOption)
{
    Command importCommand = new("import", "Import all bookmarks from a file")
    {
        inputFileOption,
        mergeOption
    };
    importCommand.SetAction(OnHandleImportCommand);
    return importCommand;
}

/// <summary>Loads bookmarks from the input file into the in-memory bookmarkService.</summary>
/// <param name="result">The parsed import command result.</param>
void OnHandleImportCommand(ParseResult result)
{
    string json = string.Empty;
    try
    {
        json = File.ReadAllText(result.GetRequiredValue(inputFileOption).FullName);
    }
    catch (ArgumentNullException ex)
    {
        Log.Error(ex, "Import filename should never be null");
        return;
    }
    catch (ArgumentException ex)
    {
        Log.Error(ex, "Unknown error on import filename | {ErrorMessage}", ex.Message);
        return;
    }
    catch (FileNotFoundException ex)
    {
        Log.Error(ex, "Import filename not found | {FileName}", ex.FileName);
        return;
    }
    catch (DirectoryNotFoundException ex)
    {
        Log.Error(ex, "Import directory not found | {ErrorMessage}", ex.Message);
        return;
    }
    catch (UnauthorizedAccessException ex)
    {
        Log.Error(ex, "Unauthorized access to import file | {ErrorMessage}", ex.Message);
        return;
    }
    catch (PathTooLongException ex)
    {
        Log.Error(ex, "Import file path too long | {ErrorMessage}", ex.Message);
        return;
    }
    catch (NotSupportedException ex)
    {
        Log.Error(ex, "Import file cannot be read | {ErrorMessage}", ex.Message);
        return;
    }
    catch (SecurityException ex)
    {
        Log.Error(ex, "Security error while accessing import file | {ErrorMessage}", ex.Message);
        return;
    }
    catch (IOException ex)
    {
        Log.Error(ex, "IO error while accessing import file | {ErrorMessage}", ex.Message);
        return;
    }

    List<Bookmark> bookmarks = [];
    try
    {
        bookmarks = JsonSerializer.Deserialize<List<Bookmark>>(json) ?? [];
        foreach (Bookmark bookmark in bookmarks)
        {
            BookmarkConflictModel? conflict = bookmarkService.Import(bookmark);
            if (conflict is not null)
            {
                Log.Information("Bookmark updated | name changed from '{OldName}' to '{NewName}' for URL '{Url}'",
                    conflict.OldName, conflict.NewName, conflict.Url);
            }
        }
    }
    catch (JsonException ex)
    {
        Log.Error(ex, "The input file is not valid JSON | {ErrorMessage}", ex.Message);
        return;
    }

    bookmarkService.Import(bookmarks, result.GetValue(mergeOption));
}
/// <summary>Handles the <c>link</c> command and validates that it has a supported action.</summary>
/// <param name="result">The parsed command result containing the link options.</param>
void OnHandleLinkCommand(ParseResult result)
{
    if (result.GetValue(listOption))
    {
        bookmarkService.ListLinks();
    }
    else
    {
        Helper.ShowErrorMessage(["The 'link' command requires a subcommand or the --list option."]);
    }
}

/// <summary>Handles the root command action when no subcommand is selected.</summary>
/// <param name="result">The parsed root command result.</param>
void OnHandleRootCommand(ParseResult result)
{
    Console.WriteLine("Hello from the root command!");
}

/// <summary>Handles adding bookmarks using values from the parsed command line.</summary>
/// <param name="result">The parsed add-command result.</param>
void OnHandleAddLinkCommand(ParseResult result)
{
    string[] names = result.GetRequiredValue(nameOption);
    string[] urls = result.GetRequiredValue(urlOption);
    string[] categories = result.GetValue(categoryOption) ?? ["No category"];

    for (int i = 0; i < names.Length; i++)
    {
        bookmarkService.AddLink(names[i], urls[i], categories.Length == 1 ? categories[0] : categories[i]);
        if (names.Length > 1)
        {
            Console.WriteLine(i + 1);
        }
    }
}

/// <summary>Handles removing bookmarks using names from the parsed command line.</summary>
/// <param name="result">The parsed remove-command result.</param>
void OnHandleRemoveLinkCommand(ParseResult result)
{
    foreach (string name in result.GetRequiredValue(nameOption))
    {
        bookmarkService.RemoveLink(name);
    }
}

/// <summary>Handles updating bookmarks using values from the parsed command line.</summary>
/// <param name="result">The parsed update-command result.</param>
void OnHandleUpdateLinkCommand(ParseResult result)
{
    string[] names = result.GetRequiredValue(nameOption);
    string[] urls = result.GetRequiredValue(urlOption);
    string[] categories = result.GetValue(categoryOption) ?? ["No category"];
    for (int i = 0; i < names.Length; i++)
    {
        bookmarkService.UpdateLink(names[i], urls[i], categories.Length == 1 ? categories[0] : categories[i]);
        if (names.Length > 1)
        {
            Console.WriteLine(i + 1);
        }
    }
}

/// <summary>Validates that each bookmark has a URL and an applicable category.</summary>
/// <param name="result">The parsed command result containing the batch options.</param>
void ValidateBookmarkBatch(CommandResult result)
{
    string[]? names = result.GetValue(nameOption);
    string[]? urls = result.GetValue(urlOption);
    string[]? categories = result.GetValue(categoryOption);

    if (names is not null && urls is not null && names.Length != urls.Length)
    {
        result.AddError("Provide the same number of names and URLs.");
    }

    if (names is not null && result.GetResult(categoryOption) is { Implicit: false } &&
        categories is not null && categories.Length != 1 && categories.Length != names.Length)
    {
        result.AddError("Provide one category or the same number of categories as names.");
    }
}

/// <summary>Creates the command that exports bookmarks to a JSON file.</summary>
/// <param name="outputFileOption">The required option that specifies the export file.</param>
Command AddExportCommand(Option<FileInfo> outputFileOption)
{
    Command addExportCommand = new("export", "Export all bookmarks to a file")
    {
        outputFileOption,
    };
    addExportCommand.SetAction(async (parseResult, cancellationToken) =>
    {
        FileInfo? outputFileOptionValue = parseResult.GetRequiredValue(outputFileOption);
        await OnHandleExportCommandAsync(outputFileOptionValue, cancellationToken);
    });
    return addExportCommand;
}

/// <summary>Serializes the in-memory bookmarks to the selected output file.</summary>
/// <param name="outputFile">The output file to write the bookmarks to.</param>
/// <param name="token">The cancellation token.</param>
async Task OnHandleExportCommandAsync(FileInfo outputFile, CancellationToken token)
{
    try
    {
        IList<Bookmark> bookmarks = bookmarkService.GetBookmarks();
        string json = JsonSerializer.Serialize(bookmarks, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(outputFile.FullName, json, token);
    }
    catch (OperationCanceledException ex)
    {
        string requested = $"Cancellation was {(ex.CancellationToken.IsCancellationRequested ? "" : "NOT")} requested by you";
        Helper.ShowWarningMessage([$"The export operation was canceled.", requested, $"Cancellation reason: {ex.Message}"]);
    }
    catch (JsonException ex)
    {
        Helper.ShowErrorMessage([$"Failed to serialize bookmarks to JSON: {ex.Message}"]);
    }
    catch (UnauthorizedAccessException ex)
    {
        Helper.ShowErrorMessage([$"Insufficient permissions to access the file: {ex.Message}"]);
    }
    catch (DirectoryNotFoundException ex)
    {
        Helper.ShowErrorMessage([$"The file {outputFile.FullName} cannot be found due to an invalid path: {ex.Message}"]);
    }
    catch (PathTooLongException ex)
    {
        Helper.ShowErrorMessage([$"The provided path exceeds the maximum length: {ex.Message}"]);
    }
    catch (Exception ex)

    {
        Helper.ShowErrorMessage([$"An unexpected exception has occurred: {ex.Message}"]);
    }
}

/// <summary>Creates the command that adds a bookmark link.</summary>
/// <param name="nameOption">The shared option for the bookmark name.</param>
/// <param name="urlOption">The shared option for the bookmark URL.</param>
/// <param name="categoryOption">The optional category for the bookmark.</param>
/// <returns>The configured <c>link add</c> command.</returns>
Command AddLinkCommand(Option<string[]> nameOption, Option<string[]> urlOption, Option<string[]> categoryOption)
{
    // Bind the options and action to "link add", rather than to the parent command.
    Command addLinkCommand = new("add", "Add a new bookmark link")
    {
        nameOption, urlOption, categoryOption
    };
    addLinkCommand.Validators.Add(ValidateBookmarkBatch);
    addLinkCommand.SetAction(OnHandleAddLinkCommand);
    return addLinkCommand;
}

/// <summary>Creates the command that removes a bookmark link.</summary>
/// <param name="nameOption">The shared option for the bookmark name.</param>
/// <returns>The configured <c>link remove</c> command.</returns>
Command RemoveLinkCommand(Option<string[]> nameOption)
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
/// <param name="categoryOption">The optional category for the bookmark.</param>
/// <returns>The configured <c>link update</c> command.</returns>
Command UpdateLinkCommand(Option<string[]> nameOption, Option<string[]> urlOption, Option<string[]> categoryOption)
{
    Command updateLinkCommand = new("update", "Update an existing bookmark link")
    {
        nameOption, urlOption, categoryOption
    };
    updateLinkCommand.Validators.Add(ValidateBookmarkBatch);
    updateLinkCommand.SetAction(OnHandleUpdateLinkCommand);
    return updateLinkCommand;
}

/// <summary>Registers handlers that flush the Serilog logger during application shutdown.</summary>
static void FreeSerilogLoggerOnShutdown()
{
    // This event is raised when the process is about to exit, 
    // allowing you to perform cleanup tasks or save data.
    AppDomain.CurrentDomain.ProcessExit += (s, e) => ExecuteShutdownTasks();

    // This event is triggered when the user presses Ctrl+C or 
    // Ctrl+Break. While it doesn't cover all shutdown scenarios, it's 
    // useful for handling user-initiated terminations.
    Console.CancelKeyPress += (s, e) => ExecuteShutdownTasks();
}

/// <summary>Flushes the logger and performs cleanup when the application shuts down.</summary>
static void ExecuteShutdownTasks()
{
    Console.WriteLine("Performing shutdown tasks...");
    // Perform cleanup tasks, save data, etc.
    Log.CloseAndFlush();
}
