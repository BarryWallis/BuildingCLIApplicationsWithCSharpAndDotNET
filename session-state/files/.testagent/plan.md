# Test Implementation Plan

## Overview
Update the Chapter05 tests against the current implementation, not the XML summaries or presumed CLI behavior. All four ledger targets have partial evidence; this is a targeted, two-phase plan, with every target assigned exactly once. Review all three existing test files, prioritize observed service drift, batch and category behavior, and avoid unrelated or redundant changes. No runtime coverage or passing baseline is claimed. Preserve the dirty workspace and all user changes; never revert or delete tracked files. Do not change production behavior, other chapters, manifests, solution, or repository Markdown. Do not scaffold projects or tests during planning.

## .NET Project Identity
- **Production project**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr\Bookmarkr.csproj`; C#, `.csproj`, `.cs`, SDK-style `net10.0`.
- **Canonical test project**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr.Tests\Bookmarkr.Tests.csproj`; C#, `.csproj`, `.cs`; existing project, not a new project.
- **Recorded entry point**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET.slnx` is zero bytes on disk; it is not evidence of saved solution registration. Caller reports loaded VS inventory confirms the canonical test project and `Bookmarkr.Tests` project filter discovered 57 tests. This is discovery, not a passing run. Do not repair the solution.
- **Test language and extensions**: C#, `.csproj`, `.cs`. **Template language argument**: `--language "C#"`, recorded for identity only; no template/scaffolding is needed.
- **Framework and conventions**: MSTest 4.5.3 metapackage; `Assert.ThrowsExactly` and modern assertions are supported. `Assert.AreEqual` uses expected first. Existing fixtures are sealed and `[DoNotParallelize]`; use explicit C# variable types, never `var`. Use existing reflection patterns, GUID temp cwd, captured console, and `finally` restoration/cleanup; preserve original failures if cleanup fails. Shared cwd and console are process-global. Reflection invocation can wrap the underlying exception; assert the actual wrapper and inner type as appropriate.

## Commands and Worker Protocol
- **Build**: each implementer directly invokes native Visual Studio `run_build` for the canonical test project; final validation attempts native solution build where loaded state supports it. Report failure or unavailable tools; the zero-byte saved solution is a separate blocker, not permission to change it.
- **Test**: each implementer directly invokes native Visual Studio `run_tests` with `filterTypes: ["Project"]` and `filterValues: ["Bookmarkr.Tests"]`. Where available, use native `get_tests` with that nonempty filter for discovery and ensure a nonzero count before treating execution/discovery as a gate; caller-reported baseline is 57, not a guaranteed post-edit count. Check loaded inventory where needed. Report actual discovery, results and failures.
- **Lint**: no lint command established in research; do not invent one.
- Native tools are unavailable in this planning invocation; caller says generator workers have them. Every sequential worker must invoke their own `run_build` and `run_tests`, not rely on another worker's result. If unavailable, explicitly report blocked validation and hand off; never substitute shell builds or test runs. A possible app invocation inside a Windows shell-parsing test is not a build/test runner.
- Assign phase 1 to implementer 1, then hand off its edits and native results to implementer 2 for phase 2; no parallel editing of shared test files. Each worker reviews existing tests before modifying them and changes only warranted cases. Use the paths below as the exact phase artifacts; new leaf test files are conditional, not mandatory if existing assertions already provide the meaningful coverage.

## Phase Summary
| Phase | Focus | Production files | Est. tests |
|-------|-------|------------------|------------|
| 1 | Correct service drift and establish useful leaf contracts | 3 | 12–20 additions or corrected cases |
| 2 | Category, batches, parser and command entry behavior | 1 | 15–25 additions or corrected cases |

---

## Phase 1: Service Drift and Leaf Contracts

### Overview
Implementer 1 first repairs the known stale expectations in the existing service fixture, then covers leaf behaviors and important service branches. The leaves have no mocking dependency; the service uses them and process-global filesystem/console state. Review the existing test cases and retain valid assertions rather than duplicating or deleting them.

### Files to Test

#### 1. Bookmark.cs
- **Source**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr\Bookmark.cs`
- **Test artifact**: existing `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr.Tests\BookmarkServiceTests.cs` (`BookmarkServiceTests`); if genuinely uncovered and clearer as a focused fixture, use `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr.Tests\BookmarkTests.cs` (`BookmarkTests`).
- **Members**: positional `Bookmark(Name, Url, Category)` and record equality; test through existing reflection or service persistence. Verify exact field values through JSON round trip and ordering, including representative category values; when not already demonstrated, verify equal values compare equal and a changed field compares unequal. Avoid superficial member-existence tests.

#### 2. Helper.cs
- **Source**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr\Helper.cs`
- **Test artifact**: existing `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr.Tests\BookmarkServiceTests.cs` (`BookmarkServiceTests`); if focused coverage is warranted use `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr.Tests\HelperTests.cs` (`HelperTests`).
- **Methods**: `ShowErrorMessage`, `ShowWarningMessage`, `ShowSuccessMessage`: verify observable message text, including line endings as implemented, through reflection or their service callers. Where the host supports it, check original `Console.ForegroundColor` is restored; always restore redirected output and global color in `finally`. Do not claim redirected output proves emitted color or make a host-dependent color assertion unconditional.

#### 3. BookmarkService.cs
- **Source**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr\BookmarkService.cs`
- **Test artifact**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr.Tests\BookmarkServiceTests.cs`; **class** `BookmarkServiceTests`.
- **`AddLink`**: replace stale blank-name/URL rejection assertions with direct-service behavior: nonduplicate blank and runtime null input can be added; distinguish this from CLI validation. Case-insensitive duplicate warns and does not add, even with success output suppressed. A successful add with `showSuccessMessage=true` prints `Bookmark successfully added!` then the current count on its own line; false prints neither. Verify data as well as messages.
- **`ListLinks`**: correct stale three-line assertions to one line per entry, `Name: <name> | URL: <url> | Category: <category>`; check multiple entries and empty list behavior against the implementation.
- **`ReadBookmarks` / `WriteBookmarks`**: missing file returns empty; representative records round-trip in order and writing replaces persisted state. Malformed JSON, JSON `null`, and wrong-shaped JSON raise `JsonException`; representative non-JSON I/O errors propagate where deterministic. Reflection wrappers must not obscure the actual contract.
- **`RemoveLink`**: existing match uses ordinal case-insensitive comparison; blank name errors, missing name warns even when success is suppressed, and a successful removal changes persisted state with applicable success-output behavior.
- **`UpdateLink`**: blank name or URL errors, missing name errors; matches ignore case; null category preserves existing, while any non-null category including empty replaces it. Nonblank URL need not be absolute and arbitrary direct-service categories are accepted. Update removes then appends with supplied name casing; assert order and persistence on a non-last item.

### Success Criteria
- [ ] All three assigned sources have meaningful coverage or existing equivalent coverage documented; only necessary `.cs` files are added or changed.
- [ ] Implementer 1 directly invokes native project `run_build` and filtered `run_tests`, reporting results, discovery and any blockers; no shell substitution.
- [ ] Existing user changes, tracked files and process-global state are preserved; hand off exact changes and unresolved failures to implementer 2.

---

## Phase 2: Category, Batch and CLI Entry

### Overview
Implementer 2 starts only after phase 1 handoff. Review and update both existing command fixtures; assign `Program.cs` here. Prioritize category and batch regressions and use already-tokenized argument arrays for in-process entry-point tests. Do not repeat equivalent cases merely to increase count.

### Files to Test

#### 1. Program.cs
- **Source**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr\Program.cs`
- **Test artifacts**: `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr.Tests\CategoryUpdateTests.cs` (`CategoryUpdateTests`) and `C:\Users\barry\source\repos\BuildingCLIApplicationsWithCSharpAndDotNET\BuildingCLIApplicationsWithCSharpAndDotNET\Chapter05\Bookmarkr.Tests\BookmarkBatchCommandTests.cs` (`BookmarkBatchCommandTests`). Review both files; modify each only where warranted.
- **Top-level entry / root and `link` actions**: greeting at root, `link --list`, bare `link` error and actual exit status, help and parser errors. Service is constructed before parsing: corrupt persisted input can throw before a parser diagnostic. Assert semantic state with existing valid data and separately absent file; after `InvokeAsync`, `WriteBookmarks` can create or rewrite the file even on parse failure, so do not assert byte-for-byte unchanged file.
- **`link add` and `link update` validation**: cover required name/url string arrays, OneOrMore, whitespace tokens, unequal name/URL counts, absolute-URI requirement (not necessarily HTTP), short and long aliases, and invalid category. Capture actual diagnostics and status without inventing text. Validation prevents actions, so compare semantic bookmark state after failed parse.
- **Category behavior**: verify allowed values `Read later`, `Tech books`, `Cooking`, `Social media`, `No category`; omitted category defaults to `No category` for both CLI add and update, unlike direct-service null. Verify one category broadcasts and multiple categories pair positionally with multiple names, including per-item update and mismatched counts. Preserve spaced values as one argv token.
- **Batch execution**: multiple names/URLs in positional order, repeated values and one-item versus multi-item output; `remove` accepts multiple names. Duplicate/missing individual items do not stop later items: verify resulting ordered JSON and warning/success output separately from actual exit status. Add/update print a 1-based position line per item only for batches longer than one, including failures; successful adds also print service success/count. Do not assume service-reported failure makes parser exit nonzero.
- **argv versus Windows shell**: earlier user `cmd.exe` commands used single-quoted arguments; advice was double quotes for values with spaces and positional multi-values, including quoting URLs containing `&`. Existing reflection tests supply already-tokenized argv and cannot validate cmd parsing. Only if robust and feasible, add a Windows-only isolated `cmd.exe` integration case invoking the already-built app with a carefully constructed raw command line in a disposable cwd; verify exact persisted spaced name/category and `&` URL, output and exit. Confirm executable path and harness behavior first, avoid network calls, and do not treat `ArgumentList` alone as proof of shell tokenization. If infeasible, report the reason and retain argv coverage without claiming shell coverage.

### Success Criteria
- [ ] Both existing command fixtures reviewed; all category and batch changes reflect current observable behavior, with no unnecessary edits.
- [ ] Implementer 2 directly invokes native project `run_build` and filtered `run_tests`; report discovery and actual outcomes, including the final native solution build attempt when supported. If any tool is unavailable, state the blocker; never substitute shell build/test.
- [ ] All four source ledger rows are assigned, and all three existing test files have been reviewed. No unrelated or tracked files are reverted or deleted.

## Deferred / Blockers
No production ledger row is deferred. The optional real `cmd.exe` integration case is conditional on a reliable executable path and harness; a non-robust shell test is not required and is not evidence of shell coverage. Native tool availability, execution failures, and the zero-byte saved solution must be reported separately; none justifies silently dropping an in-scope source.