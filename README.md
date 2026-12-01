# BuildingCLIApplicationsWithCSharpAndDotNET

## Chapter 5: Bookmarkr batches

The `link add` and `link update` commands accept multiple names and URLs. Values are paired by position, so provide the same number of each. Quote values containing spaces. Supply one category for all bookmarks, one category per bookmark, or omit it to use `No category`.

```text
bookmarkr link add --name "First link" Second --url https://example.com/first https://example.com/second --category "Read later" Cooking
bookmarkr link update --name "First link" Second --url https://example.com/new-first https://example.com/new-second --category "Tech books"
bookmarkr link remove --name "First link" Second
```

Category values must be `Read later`, `Tech books`, `Cooking`, `Social media`, or `No category`. Batch argument validation happens before any bookmark is changed; individual operations are then processed in order, and a duplicate or missing name does not prevent later operations.