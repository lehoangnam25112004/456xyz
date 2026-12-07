using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _456xyz.Migrations
{
    /// <inheritdoc />
    public partial class AddAdditionalSampleData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                WITH RECURSIVE numbers(n) AS (
                    SELECT 1
                    UNION ALL
                    SELECT n + 1 FROM numbers WHERE n < 30
                )
                INSERT INTO "Warehouses" ("Code", "Name", "Location", "IsActive")
                SELECT 'WH-MAU-' || printf('%03d', n),
                       'Kho thiết bị mẫu ' || printf('%02d', n),
                       CASE (n - 1) % 10
                           WHEN 0 THEN 'Hà Nội'
                           WHEN 1 THEN 'TP. Hồ Chí Minh'
                           WHEN 2 THEN 'Đà Nẵng'
                           WHEN 3 THEN 'Hải Phòng'
                           WHEN 4 THEN 'Cần Thơ'
                           WHEN 5 THEN 'Bình Dương'
                           WHEN 6 THEN 'Đồng Nai'
                           WHEN 7 THEN 'Khánh Hòa'
                           WHEN 8 THEN 'Thừa Thiên Huế'
                           ELSE 'Quảng Ninh'
                       END,
                       1
                FROM numbers;
                """);

            migrationBuilder.Sql("""
                WITH RECURSIVE numbers(n) AS (
                    SELECT 1
                    UNION ALL
                    SELECT n + 1 FROM numbers WHERE n < 30
                )
                INSERT INTO "Equipment" ("Code", "Name", "Manufacturer", "UnitPrice", "StockQuantity", "WarehouseId")
                SELECT 'EQ-MAU-' || printf('%03d', n),
                       CASE (n - 1) % 10
                           WHEN 0 THEN 'Máy tính xách tay'
                           WHEN 1 THEN 'Màn hình'
                           WHEN 2 THEN 'Máy in'
                           WHEN 3 THEN 'Bàn phím'
                           WHEN 4 THEN 'Chuột không dây'
                           WHEN 5 THEN 'Bộ chuyển mạch'
                           WHEN 6 THEN 'Máy quét'
                           WHEN 7 THEN 'Máy chiếu'
                           WHEN 8 THEN 'Ổ cứng di động'
                           ELSE 'Bộ lưu điện'
                       END || ' mẫu ' || printf('%02d', n),
                       CASE (n - 1) % 10
                           WHEN 0 THEN 'Lenovo'
                           WHEN 1 THEN 'Dell'
                           WHEN 2 THEN 'HP'
                           WHEN 3 THEN 'Logitech'
                           WHEN 4 THEN 'Logitech'
                           WHEN 5 THEN 'Cisco'
                           WHEN 6 THEN 'Canon'
                           WHEN 7 THEN 'Epson'
                           WHEN 8 THEN 'Samsung'
                           ELSE 'APC'
                       END,
                       printf('%d.00', 500000 + n * 250000),
                       5 + n,
                       warehouse."Id"
                FROM numbers
                JOIN "Warehouses" warehouse ON warehouse."Code" = 'WH-MAU-' || printf('%03d', n);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                WITH RECURSIVE numbers(n) AS (
                    SELECT 1
                    UNION ALL
                    SELECT n + 1 FROM numbers WHERE n < 30
                )
                DELETE FROM "Equipment"
                WHERE "Code" IN (SELECT 'EQ-MAU-' || printf('%03d', n) FROM numbers);
                """);
            migrationBuilder.Sql("""
                WITH RECURSIVE numbers(n) AS (
                    SELECT 1
                    UNION ALL
                    SELECT n + 1 FROM numbers WHERE n < 30
                )
                DELETE FROM "Warehouses"
                WHERE "Code" IN (SELECT 'WH-MAU-' || printf('%03d', n) FROM numbers);
                """);
        }
    }
}
