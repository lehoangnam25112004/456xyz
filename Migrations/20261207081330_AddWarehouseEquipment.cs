using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace _456xyz.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseEquipment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Warehouses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Location = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Warehouses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Equipment",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Manufacturer = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    StockQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    WarehouseId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Equipment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Equipment_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Warehouses",
                columns: new[] { "Id", "Code", "IsActive", "Location", "Name" },
                values: new object[,]
                {
                    { 1, "WH-HN-01", true, "Cầu Giấy, Hà Nội", "Kho thiết bị Hà Nội" },
                    { 2, "WH-HCM-01", true, "Thủ Đức, TP. Hồ Chí Minh", "Kho thiết bị TP. Hồ Chí Minh" },
                    { 3, "WH-DN-01", false, "Hải Châu, Đà Nẵng", "Kho thiết bị Đà Nẵng" }
                });

            migrationBuilder.InsertData(
                table: "Equipment",
                columns: new[] { "Id", "Code", "Manufacturer", "Name", "StockQuantity", "UnitPrice", "WarehouseId" },
                values: new object[,]
                {
                    { 1, "EQ-LAP-001", "Lenovo", "ThinkPad E14", 12, 21990000m, 1 },
                    { 2, "EQ-MON-001", "Dell", "UltraSharp U2424H", 8, 6790000m, 1 },
                    { 3, "EQ-PRN-001", "HP", "LaserJet Pro M404dn", 5, 7290000m, 2 },
                    { 4, "EQ-NET-001", "Cisco", "Catalyst 1000", 3, 15900000m, 2 },
                    { 5, "EQ-KEY-001", "Logitech", "MX Keys", 10, 2690000m, 3 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_Code",
                table: "Equipment",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_WarehouseId",
                table: "Equipment",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_Warehouses_Code",
                table: "Warehouses",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Equipment");

            migrationBuilder.DropTable(
                name: "Warehouses");
        }
    }
}
