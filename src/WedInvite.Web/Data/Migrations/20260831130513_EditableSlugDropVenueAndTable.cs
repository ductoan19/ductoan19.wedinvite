using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WedInvite.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class EditableSlugDropVenueAndTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Guests_InvitedVenue_InvitedAt",
                table: "Guests");

            migrationBuilder.DropColumn(
                name: "InvitedVenue",
                table: "Guests");

            migrationBuilder.DropColumn(
                name: "TableNumber",
                table: "Guests");

            migrationBuilder.AlterColumn<string>(
                name: "Slug",
                table: "Guests",
                type: "varchar(32)",
                unicode: false,
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(16)",
                oldUnicode: false,
                oldMaxLength: 16);

            migrationBuilder.CreateIndex(
                name: "IX_Guests_InvitedAt",
                table: "Guests",
                column: "InvitedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Guests_InvitedAt",
                table: "Guests");

            migrationBuilder.AlterColumn<string>(
                name: "Slug",
                table: "Guests",
                type: "varchar(16)",
                unicode: false,
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldUnicode: false,
                oldMaxLength: 32);

            migrationBuilder.AddColumn<string>(
                name: "InvitedVenue",
                table: "Guests",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TableNumber",
                table: "Guests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Guests_InvitedVenue_InvitedAt",
                table: "Guests",
                columns: new[] { "InvitedVenue", "InvitedAt" });
        }
    }
}
