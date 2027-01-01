# Building CLI Applications with C# and .NET

This repository contains chapter-by-chapter console application examples from *Building CLI Applications with C# and .NET*.

## Bookmarkr

Bookmarkr is expanded across several chapters and reaches its Chapter 10 SQLite-backed implementation in `BuildingCLIApplicationsWithCSharpAndDotNET/Chapter10/Bookmarkr`.

- [Chapter 7 visual guide](PROJECT-GUIDE.md)
- [Chapter 10 Bookmarkr documentation](BuildingCLIApplicationsWithCSharpAndDotNET/Chapter10/Bookmarkr/README.md)
- [Bookmarkr unit-test documentation](BuildingCLIApplicationsWithCSharpAndDotNET/Bookmarkr.UnitTests/README.md)

The Chapter 10 application provides command-line, interactive, import/export, category, and synchronization workflows backed by EF Core and SQLite.

## Build and test

From the repository root:

```powershell
dotnet build .\BuildingCLIApplicationsWithCSharpAndDotNET.slnx
dotnet test .\BuildingCLIApplicationsWithCSharpAndDotNET\Bookmarkr.UnitTests\Bookmarkr.UnitTests.csproj
```
