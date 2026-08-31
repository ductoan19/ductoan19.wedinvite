using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WedInvite.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReAddInvitedVenue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Guests_InvitedAt",
                table: "Guests");

            migrationBuilder.AddColumn<string>(
                name: "InvitedVenue",
                table: "Guests",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Groom");

            migrationBuilder.CreateIndex(
                name: "IX_Guests_InvitedVenue_InvitedAt",
                table: "Guests",
                columns: new[] { "InvitedVenue", "InvitedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Guests_InvitedVenue_InvitedAt",
                table: "Guests");

            migrationBuilder.DropColumn(
                name: "InvitedVenue",
                table: "Guests");

            migrationBuilder.CreateIndex(
                name: "IX_Guests_InvitedAt",
                table: "Guests",
                column: "InvitedAt");
        }
    }
}
