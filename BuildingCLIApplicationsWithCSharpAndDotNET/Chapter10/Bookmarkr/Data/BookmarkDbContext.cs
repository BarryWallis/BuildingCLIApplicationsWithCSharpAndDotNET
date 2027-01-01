using Microsoft.EntityFrameworkCore;

namespace Bookmarkr.Data;

/// <summary>Provides database access to Bookmarkr's persisted bookmarks.</summary>
/// <param name="options">The EF Core database context options.</param>
public sealed class BookmarkDbContext(DbContextOptions<BookmarkDbContext> options) : DbContext(options)
{
    /// <summary>Gets the bookmarks stored in the database.</summary>
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();

    /// <summary>Configures the bookmark entity and generates its database identifier.</summary>
    /// <param name="modelBuilder">The model builder used to configure EF Core entities.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        _ = modelBuilder.Entity<Bookmark>(entity =>
        {
            _ = entity.Property<int>("Id").ValueGeneratedOnAdd();
            _ = entity.HasKey("Id");
            _ = entity.Property(bookmark => bookmark.Name).IsRequired(false);
            _ = entity.Property(bookmark => bookmark.Url).IsRequired(false);
            _ = entity.Property(bookmark => bookmark.Category).IsRequired(false);
        });
    }
}
