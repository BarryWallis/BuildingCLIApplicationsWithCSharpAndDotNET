# Bookmarkr Unit Tests

This project contains MSTest unit tests for the Chapter 10 Bookmarkr application.

## Requirements

- .NET 11 SDK
- The `Chapter10/Bookmarkr/Bookmarkr.csproj` project reference

## Run

From the repository root:

```powershell
dotnet test .\BuildingCLIApplicationsWithCSharpAndDotNET\Bookmarkr.UnitTests\Bookmarkr.UnitTests.csproj
```

From this project directory:

```powershell
dotnet test
```

## Test coverage

The current suite covers command construction and import behavior:

- Import command registration and subcommand setup
- Importing valid JSON through `IBookmarkService`
- Resolving import name conflicts against the SQLite-backed bookmark service
- Link command registration and subcommand setup

The tests use:

- MSTest 4 for test discovery and assertions
- NSubstitute for service and HTTP-client dependencies
- `System.IO.Abstractions.TestingHelpers` for controlled file-system tests
- SQLite in-memory databases for service and EF Core integration tests

## Project structure

```text
Bookmarkr.UnitTests/
├── Commands/
│   ├── ImportCommandTests.cs
│   └── Link/LinkCommandTests.cs
├── MSTestSettings.cs
├── Bookmarkr.UnitTests.csproj
└── README.md
```

Tests mirror the production command namespace. Add new test classes beside the command area they validate and keep test class names in the form `<ProductionClass>Tests`.

## Writing tests

- Test public behavior exposed by the production class.
- Use NSubstitute to isolate `IBookmarkService` and `IHttpClientFactory` dependencies.
- Use `MockFileSystem` for JSON import and export scenarios.
- Use an in-memory SQLite connection for tests that exercise `BookmarkDbContext` or `BookmarkService`.
- Prefer focused assertions for returned values and received service calls.
