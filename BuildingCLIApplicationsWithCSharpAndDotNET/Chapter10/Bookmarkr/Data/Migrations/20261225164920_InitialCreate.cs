using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookmarkr.Data.Migrations;

/// <summary>Creates the initial Bookmarkr database schema and seed data.</summary>
public partial class _20261225164920_InitialCreate : Migration
{
    /// <summary>Creates the bookmarks table and inserts the initial bookmark collection.</summary>
    /// <param name="migrationBuilder">The migration builder used to create database objects.</param>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.CreateTable(
            name: "Bookmarks",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: true),
                Url = table.Column<string>(type: "TEXT", nullable: true),
                Category = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                _ = table.PrimaryKey("PK_Bookmarks", x => x.Id);
            });

        _ = migrationBuilder.InsertData(
            table: "Bookmarks",
            columns: ["Id", "Name", "Url", "Category"],
            values: new object[,]
            {
                { 1, "Packt Publishing", "https://packtpub.com/", "Tech Books" },
                { 2, "Audi cars", "https://audi.ca", "Cars" },
                { 3, "O'Reilly Media", "https://www.oreilly.com/", "Tech Books" },
                { 4, "Tesla", "https://www.tesla.com/", "Cars" },
                { 5, "Allrecipes", "https://www.allrecipes.com/", "Cooking" },
                { 6, "Twitter", "https://twitter.com/", "Social Media" },
                { 7, "Manning Publications", "https://www.manning.com/", "Tech Books" },
                { 8, "BMW", "https://www.bmw.com/", "Cars" },
                { 9, "Food Network", "https://www.foodnetwork.com/", "Cooking" },
                { 10, "Facebook", "https://www.facebook.com/", "Social Media" },
                { 11, "APress", "https://apress.com/", "Tech Books" },
                { 12, "LinkedIn", "https://www.linkedin.com/", "Social Media" },
                { 13, "Mercedes-Benz", "https://www.mercedes-benz.com/", "Cars" }
            });
    }

    /// <summary>Removes the bookmarks table when rolling back the migration.</summary>
    /// <param name="migrationBuilder">The migration builder used to remove database objects.</param>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.DropTable(
            name: "Bookmarks");
    }
}
