using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlinikTelefon : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Telefon",
                table: "Klinikler",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Klinikler",
                keyColumn: "Id",
                keyValue: 1,
                column: "Telefon",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Telefon",
                table: "Klinikler");
        }
    }
}
