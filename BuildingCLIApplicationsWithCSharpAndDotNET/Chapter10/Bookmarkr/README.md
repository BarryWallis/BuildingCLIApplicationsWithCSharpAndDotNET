# Bookmarkr

Bookmarkr is the Chapter 10 rich terminal bookmark manager. It uses System.CommandLine, the .NET Generic Host, Entity Framework Core, SQLite, Serilog, and Spectre.Console.

## Requirements

- .NET 11 SDK
- SQLite (provided by the application dependencies)

## Run

From this directory:

```powershell
dotnet run
```

Show the command help:

```powershell
dotnet run -- --help
```

The application creates and migrates its SQLite database at startup.

## Configuration

By default, the database is stored at:

```text
%LOCALAPPDATA%\Bookmarkr\bookmarkr.db
```

Set `BOOKMARKR_DB_PATH` to use another database file:

```powershell
$env:BOOKMARKR_DB_PATH = "C:\temp\bookmarkr.db"
dotnet run
```

Logging settings come from `appsettings.json`. Console information is written to standard output and rolling log files are written to `logs/log-<date>.txt`.

## Commands

| Command | Description |
| --- | --- |
| `link --list` | List bookmarks. |
| `link add --url <url> [--name <name>] [--category <category>]` | Add a bookmark. Multiple values can be supplied for batch operations. |
| `link remove --name <name>` | Remove a bookmark. |
| `link update --name <name> --url <url> [--category <category>]` | Update a bookmark. |
| `link show --name <name>` | Show matching bookmarks. |
| `category change --for-name <name>` | Change a bookmark category interactively. |
| `export --output-file <file>` | Export bookmarks as formatted JSON. |
| `import --input-file <file> [--merge]` | Import bookmarks from JSON, optionally merging instead of replacing. |
| `interactive` | Open the Spectre.Console interactive menu. |
| `sync` | Synchronize local bookmarks with the configured remote bookmark service. |

Examples:

```powershell
dotnet run -- link --list
dotnet run -- link add --name "Microsoft Learn" --url "https://learn.microsoft.com" --category "Documentation"
dotnet run -- export --output-file bookmarks.json
dotnet run -- import --input-file bookmarks.json --merge
dotnet run -- interactive
```

## Project structure

- `Program.cs` configures dependency injection, Serilog, HTTP clients, SQLite, migrations, and the command tree.
- `Bookmark.cs` defines the persisted bookmark record.
- `BookmarkConflictModel.cs` represents import name-conflict details.
- `Commands/` contains the System.CommandLine command implementations.
- `Options/` contains reusable command-line options.
- `Services/BookmarkService/` contains local bookmark and category operations.
- `Data/` contains the EF Core context and migrations.
- `ServiceAgents/` contains the remote synchronization client.
- `Helper.cs` provides formatted Spectre.Console output helpers.

## Data behavior

Bookmark names and URLs are checked by the service and database context. Imports can replace the local collection or merge with it. When the URL belongs to a different existing name, the import reports a name conflict before applying the import operation.
