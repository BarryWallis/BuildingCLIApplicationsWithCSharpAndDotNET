using Microsoft.EntityFrameworkCore;

namespace Bookmarkr.Data;

/// <summary>Provides database access to Bookmarkr's persisted bookmarks.</summary>
public sealed class BookmarkDbContext(DbContextOptions<BookmarkDbContext> options) : DbContext(options)
{
    /// <summary>Gets the bookmarks stored in the database.</summary>
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();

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
