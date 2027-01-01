using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Bookmarkr09.Data;

/// <summary>Creates the database context for EF Core design-time commands.</summary>
public sealed class BookmarkDbContextFactory : IDesignTimeDbContextFactory<BookmarkDbContext>
{
    /// <summary>Creates a context configured for the SQLite database.</summary>
    /// <param name="args">Arguments supplied by EF Core tooling.</param>
    /// <returns>A configured database context.</returns>
    public BookmarkDbContext CreateDbContext(string[] args)
    {
        DbContextOptions<BookmarkDbContext> options = new DbContextOptionsBuilder<BookmarkDbContext>()
            .UseSqlite("Data Source=bookmarkr-design.db")
            .Options;

        return new BookmarkDbContext(options);
    }
}
