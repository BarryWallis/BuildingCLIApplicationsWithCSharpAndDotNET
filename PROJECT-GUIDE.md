# Chapter 7 visual guide

Chapter 7 is the rich terminal UI version of Bookmarkr. It combines `System.CommandLine`, the .NET Generic Host, Serilog, and Spectre.Console in one console executable.

## Project layout

```text
Chapter07/Bookmarkr/
├── Bookmarkr.csproj          # .NET 11 console dependencies
├── Program.cs                # Host setup, command tree, and UI handlers
├── BookmarkService.cs        # In-memory bookmark operations
├── Bookmark.cs               # Bookmark record: name, URL, category
├── BookmarkConflictModel.cs  # Import name-conflict details
├── Helper.cs                 # Colored success, warning, and error output
└── appsettings.json          # Console and rolling-file Serilog settings
```

## Application startup

```mermaid
flowchart TD
	Main["dotnet run"] --> Host["Host.CreateApplicationBuilder"]
	Host --> DI["Register BookmarkService and Serilog"]
	DI --> Build["Build IHost"]
	Build --> Service["Resolve BookmarkService"]
	Service --> Commands["Build the System.CommandLine command tree"]
	Commands --> Parse["Parse args and invoke the selected action"]
	Parse --> Exit["Return exit status"]
```

The host registers `BookmarkService` as a singleton. Serilog reads `appsettings.json` and writes information to the console and rolling daily files under `logs/`.

## Command hierarchy

```mermaid
flowchart TD
	Root["bookmarkr"] --> Link["link"]
	Root --> Export["export"]
	Root --> Import["import"]
	Root --> Interactive["interactive"]
	Root --> Category["category"]

	Link --> List["--list"]
	Link --> Add["add"]
	Link --> Remove["remove"]
	Link --> Update["update"]
	Link --> Show["show"]

	Category --> CategoryChange["change --for-name"]
```

The command-line layer in `Program.cs` is responsible for parsing, validation, and routing. The `BookmarkService` performs the actual bookmark operations.

## Command flow

```mermaid
sequenceDiagram
	actor User
	participant CL as System.CommandLine
	participant P as Program handlers
	participant S as BookmarkService
	participant C as Console or Spectre

	User->>CL: bookmarkr <command> [options]
	CL->>CL: Parse and validate arguments
	CL->>P: Invoke command action
	P->>S: Add, remove, update, find, or import
	S-->>P: Updated collection or warning/error
	P->>C: Render text, table, tree, prompt, or progress
	C-->>User: Visible result
```

## Core data and service

```mermaid
classDiagram
	class Bookmark {
		<<record>>
		+string Name
		+string Url
		+string Category
	}

	class BookmarkConflictModel {
		<<record>>
		+string OldName
		+string NewName
		+string Url
	}

	class BookmarkService {
		-List~Bookmark~ _bookmarks
		+AddLink(name, url, category)
		+RemoveLink(name)
		+UpdateLink(name, url, category)
		+ListLinks()
		+GetBookmarks()
		+GetBookmarksByCategory(category)
		+GetBookmarkByName(name)
		+GetCategories()
		+Import(bookmark)
		+Import(bookmarks, isMerging)
	}

	BookmarkService "1" *-- "many" Bookmark
```

Bookmark names and URLs are case-insensitively checked by the service. Chapter 7 starts with a sample collection organized into Tech Books, Cars, Social Media, and Cooking categories.

## Interactive mode

```mermaid
flowchart TD
	Start["bookmarkr interactive"] --> Menu["Spectre.Console selection menu"]
	Menu --> Export["Export bookmarks to file"]
	Menu --> View["View grouped bookmarks"]
	Menu --> Exit["Exit program"]

	Export --> Path["Prompt for output filename"]
	Path --> Progress["Write JSON Lines and show progress"]

	View --> Tree["Build category tree"]
	Tree --> Render["Render bookmark names and URLs"]
```

Interactive export asks for a filename and writes one bookmark as JSON on each line while displaying a Spectre.Console progress task. Interactive viewing builds a tree containing category nodes and bookmark nodes.

## Other UI features

- `link show` renders one or more bookmarks in a Spectre.Console table.
- `category change --for-name <name>` finds the bookmark, then opens a category selection prompt.
- `Helper` provides emoji and markup for success, warning, and error messages.
- Serilog logs import conflicts and file/read failures; application exit flushes the logger.
- `export` can run as an ordinary command and writes formatted JSON asynchronously.

## Run Chapter 7

From the repository solution directory:

```text
cd BuildingCLIApplicationsWithCSharpAndDotNET\Chapter07\Bookmarkr
dotnet run
```

Useful examples:

```text
dotnet run -- --help
dotnet run -- link --list
dotnet run -- link show --name "Packt Publishing"
dotnet run -- category change --for-name "Packt Publishing"
dotnet run -- interactive
```
