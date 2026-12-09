# Test Implementation Plan

## Overview
Update and validate the existing MSTest suites in the three loaded test projects against the delivered source tree. Scope is deliberately corrective, not a broad coverage expansion: diagnose and repair the 25 failing root CLI tests while keeping assertions aligned with current production behavior, then preserve compatibility of the currently passing Chapter 4 and Chapter 5 suites. Do not modify production source, project files, solution wiring, or runner configuration. Assign every existing test source file in the three projects to one phase; Chapter 3 has no existing test suite, so do not add one under this request.

Baseline native discovery and execution: `Bookmarkr.Tests` discovered 67 tests (42 passed, 25 failed); all root failures are in `BookmarkBatchCommandTests.cs` and `CategoryUpdateTests.cs`. `Bookmarkr04.Tests` discovered/passed 32/32; `Bookmarkr05.Tests` discovered/passed 65/65. Native project names are confirmed. Keep the full-solution source boundary and authoritative `.testagent/scope-ledger.md`; this plan's implementation scope is the nine existing test-project `.cs` files listed below.

## .NET Project Identity
- **Production projects**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Bookmarkr\Bookmarkr.csproj` (C#, `.csproj` / `.cs`); `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter04\BookMarkr\Bookmarkr04.csproj` (C#, `.csproj` / `.cs`); `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr\Bookmarkr05.csproj` (C#, `.csproj` / `.cs`). The saved solution also contains the two Chapter 3 production projects, which have no existing test project in this scope.
- **Canonical test projects and entry point**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Bookmarkr.Tests\Bookmarkr.Tests.csproj` (loaded name `Bookmarkr.Tests`); `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter04\BookMarkr.Tests\Bookmarkr04.Tests.csproj` (loaded name `Bookmarkr04.Tests`); `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr.Tests\Bookmarkr05.Tests.csproj` (loaded name `Bookmarkr05.Tests`). Solution entry point: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET.slnx`.
- **Test language and extensions**: C#, `.csproj`, `.cs`; retain all existing test files in their canonical test projects. All are SDK-style with implicit C# file inclusion.
- **Test framework/runner**: MSTest 4.5.3 on Microsoft Testing Platform; do not upgrade or change test project/runner configuration. MSTest 4.x APIs are permitted. Use version-compatible existing conventions; where an assertion needs adjustment, prefer precise assertions, expected-first `Assert.AreEqual(expected, actual)`, and `Assert.ThrowsExactly` when exact exception type is part of the current behavior. MSTest 4.x generic `Assert.IsInstanceOfType<T>(value)` returns the typed value. Preserve established data-driven attributes, lifecycle, console/temp-directory isolation, and `[DoNotParallelize]` usage.
- **Template language argument**: `--language csharp` (the production and test language is confirmed as C#).

## Commands
- **Build**: Native Visual Studio `run_build(projectPath: null)` for the full solution; project-specific builds use each canonical test project path.
- **Test/discovery**: Native Visual Studio `get_tests` and `run_tests`. For each scoped run, use `filterTypes: ["Project"]` and `filterValues: ["Bookmarkr.Tests"]`, then `Bookmarkr04.Tests`, then `Bookmarkr05.Tests`; verify nonzero discovery and passing execution counts. These three project names are confirmed loaded names.
- **Final solution test**: Native Visual Studio `run_tests` without a project filter, after all three scoped projects have been validated; require nonzero discovery and successful completion for the solution's loaded tests.
- **Lint**: None recorded in research.

## Phase Summary
| Phase | Focus | Files | Est. Tests |
|-------|-------|-------:|-----------:|
| 1 | Repair root CLI test failures and confirm root suite | 3 | 67 |
| 2 | Preserve Chapter 4 persistence/service test compatibility | 3 | 32 |
| 3 | Preserve Chapter 5 service/CLI test compatibility | 3 | 65 |

---

## Phase 1: Root Bookmarkr CLI Regression Fixes

### Overview
Begin with the only failing suite. Investigate all 25 baseline failures, confined to the two CLI-focused test files, and update existing test setup, reflection/entry-point assumptions, or expected assertions only as evidence requires. Keep every assertion tied to delivered production behavior; do not change production code or project wiring. Confirm the full root suite discovers and passes all 67 tests.

### Files to Test

#### 1. BookmarkBatchCommandTests.cs
- **Source under test**: `Bookmarkr/Program.cs` and its CLI-facing service behavior.
- **Test File**: `Bookmarkr.Tests/BookmarkBatchCommandTests.cs`
- **Test Class**: `BookmarkBatchCommandTests`
- **Methods to Test/Update**: Every existing `[TestMethod]` in the class, prioritizing the failing cases (all root batch-command failures are in this file or `CategoryUpdateTests.cs`).
- **Scenarios**: Existing batch command invocation/argument handling, command outcomes and exit behavior, console output/error, and observable state/file effects. Correct stale test assumptions only when contradicted by the delivered CLI behavior; retain meaningful assertions for each scenario and isolate process-global console/current-directory state with the suite's established cleanup conventions.

#### 2. BookmarkServiceTests.cs
- **Source under test**: `Bookmarkr/BookmarkService.cs`, `Bookmarkr/Bookmark.cs`, `Bookmarkr/BookmarkConflictModel.cs`, and `Bookmarkr/Helper.cs`.
- **Test File**: `Bookmarkr.Tests/BookmarkServiceTests.cs`
- **Test Class**: `BookmarkServiceTests`
- **Methods to Test/Update**: All existing service, record/conflict, and helper-output test methods. Preserve passing behavior-focused coverage; change only test code demonstrated to be incompatible with the delivered source.
- **Scenarios**: Existing service state changes and error paths, import/merge/conflict behavior, bookmark value behavior, and helper message/output behavior. Verify results and side effects rather than only invocation or presence.

#### 3. CategoryUpdateTests.cs
- **Source under test**: `Bookmarkr/Program.cs` and category-update service behavior.
- **Test File**: `Bookmarkr.Tests/CategoryUpdateTests.cs`
- **Test Class**: `CategoryUpdateTests`
- **Methods to Test/Update**: Every existing category-update CLI test method; diagnose and repair the failures among the 25 root failures.
- **Scenarios**: Existing valid and invalid category-update inputs, resulting bookmark/category state, CLI output/error, and failure/exit behavior. Match expectations to current production semantics without weakening assertions or introducing speculative production changes.

### Success Criteria
- [ ] All three existing root test files are reviewed; test changes remain confined to the existing test project.
- [ ] Native root discovery reports the expected nonzero suite (baseline 67); all tests pass.
- [ ] No production source, project, solution, or runner wiring is changed.

---

## Phase 2: Chapter 4 Bookmarkr Compatibility

### Overview
Validate the existing Chapter 4 suite against its delivered source without broadening the suite or disturbing its already-passing behavior. Make a test-only compatibility correction only if a concrete mismatch is found; otherwise retain the tests unchanged and record the passing native result. Preserve Chapter 4's assembly-level parallelization policy and the tests' file/temp-directory isolation.

### Files to Test

#### 1. BookmarkFileTests.cs
- **Source under test**: `Chapter04/BookMarkr/BookmarkService.cs` and `Chapter04/BookMarkr/Bookmark.cs`.
- **Test File**: `Chapter04/BookMarkr.Tests/BookmarkFileTests.cs`
- **Test Class**: `BookmarkFileTests`
- **Methods to Test/Update**: Every existing file-persistence test method.
- **Scenarios**: Existing serialization/read-write round trips, file contents and resulting bookmark state, and the suite's current error/edge cases. Keep assertions aligned with Chapter 4's current persistence format and behavior.

#### 2. BookmarkServiceTests.cs
- **Source under test**: `Chapter04/BookMarkr/BookmarkService.cs`, `Bookmark.cs`, and `Helper.cs`.
- **Test File**: `Chapter04/BookMarkr.Tests/BookmarkServiceTests.cs`
- **Test Class**: `BookmarkServiceTests`
- **Methods to Test/Update**: Every existing service and helper-output test method.
- **Scenarios**: Existing service operations, state and error outcomes, and helper messages. Preserve reflection lookup and test isolation conventions that currently execute successfully; update only a proven test/source identity mismatch.

#### 3. MSTestSettings.cs
- **Source**: `Chapter04/BookMarkr.Tests/MSTestSettings.cs`
- **Test File**: `Chapter04/BookMarkr.Tests/MSTestSettings.cs` (existing assembly-level test configuration; not a test class)
- **Test Class**: None; retain the existing assembly-level `Parallelize(Scope = ExecutionScope.MethodLevel)` setting.
- **Methods to Test/Update**: None. Confirm configuration remains intact and compatible; do not modify unless an observed native test failure requires a test-configuration correction, and do not alter project/runner wiring.

### Success Criteria
- [ ] Every existing Chapter 4 test source file is assigned and checked.
- [ ] Native discovery is nonzero and the Chapter 4 suite passes (baseline 32/32).
- [ ] Existing Chapter 4 parallelization and persistence isolation conventions remain intact.

---

## Phase 3: Chapter 5 Bookmarkr Compatibility

### Overview
Validate all existing Chapter 5 service and CLI tests against the delivered Chapter 5 source. Baseline is already passing; preserve working assertions and behavior while making only evidence-backed test-code corrections if a compatibility issue appears. Run this project natively before the final solution-wide build and test pass.

### Files to Test

#### 1. BookmarkBatchCommandTests.cs
- **Source under test**: `Chapter05/Bookmarkr/Program.cs` and CLI-facing service behavior.
- **Test File**: `Chapter05/Bookmarkr.Tests/BookmarkBatchCommandTests.cs`
- **Test Class**: `BookmarkBatchCommandTests`
- **Methods to Test/Update**: Every existing batch CLI test method.
- **Scenarios**: Existing batch invocation and argument cases, output/error and command outcomes, and observable state/file effects. Keep expected behavior specific to Chapter 5 and retain cleanup for console and temporary working-directory changes.

#### 2. BookmarkServiceTests.cs
- **Source under test**: `Chapter05/Bookmarkr/BookmarkService.cs`, `Bookmark.cs`, and `Helper.cs`.
- **Test File**: `Chapter05/Bookmarkr.Tests/BookmarkServiceTests.cs`
- **Test Class**: `BookmarkServiceTests`
- **Methods to Test/Update**: Every existing service, bookmark-value, and helper-output test method.
- **Scenarios**: Existing service operations, persisted/state outcomes, expected errors, record behavior, and messages. Preserve meaningful state/output assertions and current production semantics.

#### 3. CategoryUpdateTests.cs
- **Source under test**: `Chapter05/Bookmarkr/Program.cs` and category-update service behavior.
- **Test File**: `Chapter05/Bookmarkr.Tests/CategoryUpdateTests.cs`
- **Test Class**: `CategoryUpdateTests`
- **Methods to Test/Update**: Every existing category-update test method.
- **Scenarios**: Existing valid/invalid update cases, resulting state, output/error, and failure behavior; ensure assertions describe the delivered Chapter 5 implementation.

### Success Criteria
- [ ] All three existing Chapter 5 test files are reviewed; any changes are limited to test code.
- [ ] Native discovery is nonzero and the Chapter 5 suite passes (baseline 65/65).
- [ ] After all phases, native full-solution build succeeds and unfiltered native solution tests discover and pass the loaded suites.
- [ ] Delivered production code and project/solution wiring remain unchanged; full-solution scope ledger is preserved.
