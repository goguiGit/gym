using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GymMarket.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialLookups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Equipment",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WgerId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Equipment", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Muscles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    WgerId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Muscles", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Equipment",
                columns: new[] { "Id", "Name", "WgerId" },
                values: new object[,]
                {
                    { 1, "Barra", 1 },
                    { 2, "Barra Z", 2 },
                    { 3, "Mancuerna", 3 },
                    { 4, "Colchoneta", 4 },
                    { 5, "Fitball", 5 },
                    { 6, "Barra de dominadas", 6 },
                    { 7, "Peso corporal", 7 },
                    { 8, "Banco", 8 },
                    { 9, "Banco inclinado", 9 },
                    { 10, "Kettlebell", 10 },
                    { 11, "Banda elástica", 11 },
                    { 12, "Polea", 12 }
                });

            migrationBuilder.InsertData(
                table: "Muscles",
                columns: new[] { "Id", "Name", "WgerId" },
                values: new object[,]
                {
                    { 1, "Bíceps", 1 },
                    { 2, "Deltoides anterior", 2 },
                    { 3, "Serrato anterior", 3 },
                    { 4, "Pectoral", 4 },
                    { 5, "Tríceps", 5 },
                    { 6, "Recto abdominal", 6 },
                    { 7, "Gemelos", 7 },
                    { 8, "Glúteos", 8 },
                    { 9, "Trapecio", 9 },
                    { 10, "Cuádriceps", 10 },
                    { 11, "Isquiotibiales", 11 },
                    { 12, "Dorsal ancho", 12 },
                    { 13, "Braquial", 13 },
                    { 14, "Oblicuos", 14 },
                    { 15, "Sóleo", 15 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_Name",
                table: "Equipment",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_WgerId",
                table: "Equipment",
                column: "WgerId",
                unique: true,
                filter: "[WgerId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Muscles_Name",
                table: "Muscles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Muscles_WgerId",
                table: "Muscles",
                column: "WgerId",
                unique: true,
                filter: "[WgerId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Equipment");

            migrationBuilder.DropTable(
                name: "Muscles");
        }
    }
}
