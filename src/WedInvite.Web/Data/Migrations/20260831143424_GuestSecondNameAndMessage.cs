using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WedInvite.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class GuestSecondNameAndMessage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DisplayName2",
                table: "Guests",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonalMessage2",
                table: "Guests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DisplayName2",
                table: "Guests");

            migrationBuilder.DropColumn(
                name: "PersonalMessage2",
                table: "Guests");
        }
    }
}
