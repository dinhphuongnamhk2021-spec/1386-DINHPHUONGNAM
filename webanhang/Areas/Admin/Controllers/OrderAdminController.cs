using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using webanhang.Data;
using webanhang.Models;

namespace webanhang.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class OrderAdminController : Controller
    {
        private readonly ApplicationDbContext _db;

        public OrderAdminController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: /Admin/OrderAdmin
        // Cho phép lọc theo trạng thái
        public IActionResult Index(OrderStatus? status)
        {
            var query = _db.Orders.AsQueryable();
            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            var orders = query.OrderByDescending(o => o.OrderDate).ToList();
            ViewBag.CurrentStatusFilter = status;
            return View(orders);
        }

        // POST: /Admin/OrderAdmin/UpdateStatus
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus newStatus)
        {
            var order = await _db.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            order.Status = newStatus;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật trạng thái đơn hàng {order.OrderNumber} thành công.";
            return RedirectToAction(nameof(Index), new { status = ViewBag.CurrentStatusFilter });
        }

        // GET: /Admin/OrderAdmin/ExportToCsv
        public IActionResult ExportToCsv(OrderStatus? status)
        {
            var query = _db.Orders.AsQueryable();
            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            var orders = query.OrderByDescending(o => o.OrderDate).ToList();

            var csvBuilder = new StringBuilder();
            // Header CSV với UTF-8 BOM
            csvBuilder.AppendLine("Mã đơn hàng,Khách hàng,Số điện thoại,Địa chỉ,Ngày đặt,Trạng thái,Tạm tính,Giảm giá,Tổng thanh toán,Phương thức");

            foreach (var o in orders)
            {
                string statusText = o.Status switch
                {
                    OrderStatus.Pending => "Chờ xác nhận",
                    OrderStatus.Confirmed => "Đã xác nhận",
                    OrderStatus.Shipped => "Đã gửi hàng",
                    OrderStatus.Shipping => "Đang vận chuyển",
                    OrderStatus.Delivered => "Đã giao",
                    OrderStatus.Cancelled => "Đã hủy",
                    _ => o.Status.ToString()
                };

                // Tránh lỗi dấu phẩy trong địa chỉ
                string escapedAddress = $"\"{o.Address.Replace("\"", "\"\"")}\"";
                string escapedName = $"\"{o.CustomerName.Replace("\"", "\"\"")}\"";

                csvBuilder.AppendLine($"{o.OrderNumber},{escapedName},{o.Phone},{escapedAddress},{o.OrderDate:dd/MM/yyyy HH:mm},{statusText},{o.Subtotal},{o.Discount},{o.Total},{o.PaymentMethod}");
            }

            var fileContent = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csvBuilder.ToString())).ToArray();
            return File(fileContent, "text/csv", $"BaoCaoDonHang_{DateTime.Now:yyyyMMdd}.csv");
        }

        // GET: /Admin/OrderAdmin/Revenue
        public IActionResult Revenue()
        {
            var orders = _db.Orders.ToList();

            // Tính toán KPI
            decimal totalRevenue = orders.Where(o => o.Status == OrderStatus.Delivered).Sum(o => o.Total);
            int totalOrders = orders.Count;
            int deliveredOrdersCount = orders.Count(o => o.Status == OrderStatus.Delivered);
            decimal aov = deliveredOrdersCount > 0 ? totalRevenue / deliveredOrdersCount : 0;

            // Mô phỏng tỷ lệ chuyển đổi: dựa trên số lượng đơn hàng trên lượt truy cập (truy cập giả định = đơn hàng * 15 + 100)
            double simulatedVisits = (totalOrders * 15) + 120;
            double conversionRate = simulatedVisits > 0 ? ((double)totalOrders / simulatedVisits) * 100 : 0;

            // Xu hướng doanh thu 7 ngày gần nhất
            var last7Days = Enumerable.Range(0, 7)
                .Select(i => DateTime.Today.AddDays(-i))
                .OrderBy(d => d)
                .ToList();

            var revenueTrend = new List<object>();
            foreach (var day in last7Days)
            {
                decimal dayRev = orders
                    .Where(o => o.Status == OrderStatus.Delivered && o.OrderDate.Date == day.Date)
                    .Sum(o => o.Total);

                revenueTrend.Add(new
                {
                    date = day.ToString("dd/MM"),
                    amount = dayRev
                });
            }

            // Top sản phẩm bán chạy nhất dựa trên SoldCount
            var topProducts = _db.Products
                .Include(p => p.Category)
                .OrderByDescending(p => p.SoldCount)
                .Take(5)
                .Select(p => new TopProductViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    CategoryName = p.Category != null ? p.Category.Name : "Không phân loại",
                    Price = p.Price,
                    SoldCount = p.SoldCount,
                    ImageUrl = p.ImageUrl ?? ""
                })
                .ToList();

            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.AOV = aov;
            ViewBag.ConversionRate = conversionRate;
            ViewBag.RevenueTrendJson = JsonSerializer.Serialize(revenueTrend);
            ViewBag.TopProducts = topProducts;

            return View();
        }
    }

    public class TopProductViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int SoldCount { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
    }
}
