using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlinikAdiUtaVet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Klinikler",
                keyColumn: "Id",
                keyValue: 1,
                column: "Ad",
                value: "UtaVet Veteriner Kliniği");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Klinikler",
                keyColumn: "Id",
                keyValue: 1,
                column: "Ad",
                value: "Venpati Veteriner Kliniği");
        }
    }
}
