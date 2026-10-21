using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WedInvite.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class GuestSlug2 : Migration
    {
        // SlugGenerator's alphabet, copied rather than referenced so this
        // migration keeps doing the same thing if the generator ever changes.
        private const string Alphabet = "23456789bcdfghjkmnpqrstvwxz";

        // An 8-character code in T-SQL. Every NEWID() call is evaluated per row and
        // per position. The modulo sits inside ABS because ABS(CHECKSUM(...))
        // overflows when CHECKSUM returns int.MinValue.
        private static readonly string RandomSlug = string.Join(
            " + ",
            Enumerable.Repeat(
                $"SUBSTRING('{Alphabet}', ABS(CHECKSUM(NEWID()) % {Alphabet.Length}) + 1, 1)", 8));

        // Slug and Slug2 share one URL space, so a code may not repeat another
        // guest's Slug2 or Slug.
        private const string Clashes =
            """
            EXISTS (SELECT 1 FROM Guests o
                    WHERE o.Id <> g.Id AND (o.Slug2 = g.Slug2 OR o.Slug = g.Slug2))
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Slug2",
                table: "Guests",
                type: "varchar(32)",
                unicode: false,
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            // Fill existing guests before the unique index goes on, then redraw
            // any clash until none is left.
            migrationBuilder.Sql(
                $"""
                UPDATE Guests SET Slug2 = {RandomSlug};

                WHILE EXISTS (SELECT 1 FROM Guests g WHERE {Clashes})
                    UPDATE g SET Slug2 = {RandomSlug}
                    FROM Guests g
                    WHERE {Clashes};
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Guests_Slug2",
                table: "Guests",
                column: "Slug2",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Guests_Slug2",
                table: "Guests");

            migrationBuilder.DropColumn(
                name: "Slug2",
                table: "Guests");
        }
    }
}
