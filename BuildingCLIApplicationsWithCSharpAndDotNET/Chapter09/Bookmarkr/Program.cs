using Bookmarkr.Commands;
using Bookmarkr.Commands.Category;
using Bookmarkr.Commands.Link;
using Bookmarkr.ServiceAgents.BookmarkrSyncrServiceAgent;
using Bookmarkr.Services.BookmarkService;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using System.CommandLine;

FreeSerilogLoggerOnShutdown();

HostApplicationBuilder builder = Host.CreateApplicationBuilder();

const string clientName = "bookmarkrSyncr";

builder.Services.AddSingleton<IBookmarkService, BookmarkService>()
                .AddScoped<IBookmarkrSyncrServiceAgent, BookmarkrSyncrServiceAgent>()
                .AddSerilog((config) =>
                {
                    IConfigurationRoot configuration = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory())
                                                                                 .AddJsonFile("appsettings.json")
                                                                                 .Build();
                    _ = config.ReadFrom.Configuration(configuration);
                })
                .AddHttpClient(clientName, static client =>
                {
                    client.BaseAddress = new Uri("https://bookmarkrsyncr-api.azurewebsites.net");
                    client.DefaultRequestHeaders.Add("Accept", "application/json");
                    client.DefaultRequestHeaders.Add("User-Agent", "Bookmarkr");
                });

using IHost host = builder.Build();
IBookmarkService bookmarkService = host.Services.GetRequiredService<IBookmarkService>();
IBookmarkrSyncrServiceAgent bookmarkrSyncrServiceAgent = host.Services.GetRequiredService<IBookmarkrSyncrServiceAgent>();

// The root action runs when no subcommand is selected.
RootCommand rootCommand = [with("Bookmarkr is a bookmark manager provided as a CLI application.")];
rootCommand.SetAction(async static (parseResult, cancellationToken) =>
{
    Console.WriteLine("Hello from the root command!");
});

LinkCommand linkCommand = new(rootCommand, bookmarkService);
AddLinkCommand addLinkCommand = new(bookmarkService, linkCommand);
RemoveLinkCommand removeLinkCommand = new(bookmarkService, linkCommand);
UpdateLinkCommand updateLinkCommand = new(bookmarkService, linkCommand);
ShowLinkCommand showLinkCommand = new(bookmarkService, linkCommand);
ExportCommand exportCommand = new(bookmarkService, rootCommand);
ImportCommand importCommand = new(bookmarkService, rootCommand);
CategoryCommand categoryCommand = new(rootCommand);
CategoryChangeCommand categoryChangeCommand = new(bookmarkService, categoryCommand);
InteractiveCommand interactiveCommand = new(bookmarkService, rootCommand);
SyncCommand syncCommand = new(bookmarkrSyncrServiceAgent, bookmarkService, rootCommand);

// Parse the command line, invoke its selected action, and return the resulting exit code.
int exitStatus = await rootCommand.Parse(args).InvokeAsync();
return exitStatus;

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
