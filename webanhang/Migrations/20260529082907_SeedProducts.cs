using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace webanhang.Migrations
{
    /// <inheritdoc />
    public partial class SeedProducts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "AlternativeImages", "CategoryId", "Description", "ImageUrl", "Name", "Price" },
                values: new object[,]
                {
                    { 1, "[\"https://images.unsplash.com/photo-1695048132845-eec32b904df9?q=80\\u0026w=800\\u0026auto=format\\u0026fit=crop\",\"https://images.unsplash.com/photo-1695048065096-7c6031f7ccbc?q=80\\u0026w=800\\u0026auto=format\\u0026fit=crop\"]", 1, "iPhone 15 Pro Max 256GB - Titanium tự nhiên, camera siêu sắc nét, hiệu năng đỉnh cao với chip A17 Pro.", "https://images.unsplash.com/photo-1695048133142-1a20484d2569?q=80&w=800&auto=format&fit=crop", "iPhone 15 Pro Max", 35000000m },
                    { 2, "[\"https://images.unsplash.com/photo-1611186871348-b1ce696e52c9?q=80\\u0026w=800\\u0026auto=format\\u0026fit=crop\"]", 2, "MacBook Pro 14 inch chip M3 Max - Sức mạnh xử lý đỉnh cao, thời lượng pin lên đến 22 giờ.", "https://images.unsplash.com/photo-1517336714731-489689fd1ca8?q=80&w=800&auto=format&fit=crop", "MacBook Pro M3 Max", 45000000m },
                    { 3, "[\"https://images.unsplash.com/photo-1600294037681-c80b4cb5b434?q=80\\u0026w=800\\u0026auto=format\\u0026fit=crop\"]", 3, "AirPods Pro thế hệ thứ 2 bản nâng cấp cổng sạc USB-C. Khả năng chống ồn chủ động tốt gấp đôi.", "https://images.unsplash.com/photo-1588444839799-eb6cd27e3e26?q=80&w=800&auto=format&fit=crop", "AirPods Pro 2 USB-C", 6500000m },
                    { 4, "[\"https://images.unsplash.com/photo-1610945415295-d9bbf067e59c?q=80\\u0026w=800\\u0026auto=format\\u0026fit=crop\"]", 1, "Galaxy S24 Ultra với bút S Pen, camera 200MP, màn hình Dynamic AMOLED 2X 6.8 inch.", "https://images.unsplash.com/photo-1610945265064-0e34e5519bbf?q=80&w=800&auto=format&fit=crop", "Samsung Galaxy S24 Ultra", 28990000m },
                    { 5, "[]", 2, "Laptop Dell XPS 15 màn hình OLED 3.5K, Intel Core i7 thế hệ mới, RAM 32GB, SSD 1TB.", "https://images.unsplash.com/photo-1593642632823-8f785ba67e45?q=80&w=800&auto=format&fit=crop", "Dell XPS 15 OLED", 38500000m },
                    { 6, "[]", 3, "Apple Watch Ultra 2 vỏ titan, màn hình sáng nhất, pin 36 giờ, chống nước WR100.", "https://images.unsplash.com/photo-1434493789847-2f02dc6ca35d?q=80&w=800&auto=format&fit=crop", "Apple Watch Ultra 2", 18990000m },
                    { 7, "[]", 2, "iPad Pro 13 inch chip M4, màn hình Ultra Retina XDR tandem OLED, hỗ trợ Apple Pencil Pro.", "https://images.unsplash.com/photo-1544244015-0df4b3ffc6b0?q=80&w=800&auto=format&fit=crop", "iPad Pro M4 13 inch", 32990000m },
                    { 8, "[]", 3, "Tai nghe chống ồn hàng đầu Sony WH-1000XM5 — âm thanh Hi-Res, pin 30 giờ.", "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?q=80&w=800&auto=format&fit=crop", "Sony WH-1000XM5", 7490000m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 8);
        }
    }
}
