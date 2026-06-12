using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using webanhang.Data;
using webanhang.Models;

namespace webanhang.Controllers
{
    [ApiController]
    [Route("api/orders")]
    public class OrderApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderApiController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // POST: /api/orders/apply-coupon
        [HttpPost("apply-coupon")]
        public async Task<IActionResult> ApplyCoupon([FromBody] CouponRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Code))
            {
                return BadRequest(new { success = false, message = "Mã giảm giá không hợp lệ." });
            }

            string code = request.Code.Trim().ToUpper();
            decimal subtotal = request.Subtotal;
            decimal discount = 0;
            string message = "Áp dụng mã giảm giá thành công!";

            // Look up voucher from DB
            var voucher = await _db.Vouchers.FirstOrDefaultAsync(v => v.Code == code && v.IsActive);
            if (voucher == null)
            {
                return Ok(new { success = false, message = "Mã giảm giá không tồn tại hoặc đã hết hạn." });
            }

            // Calculate discount based on percentage
            discount = subtotal * (voucher.DiscountPercent / 100m);

            return Ok(new { success = true, discount = discount, message = message });
        }

        // POST: /api/orders/create
        [HttpPost("create")]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto dto)
        {
            if (dto == null || dto.CartItems == null || !dto.CartItems.Any())
            {
                return BadRequest(new { success = false, message = "Giỏ hàng trống." });
            }

            if (string.IsNullOrWhiteSpace(dto.CustomerName) || string.IsNullOrWhiteSpace(dto.Phone) || string.IsNullOrWhiteSpace(dto.Address))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập đầy đủ thông tin giao hàng." });
            }

            // Tính toán tạm tính từ các sản phẩm trong giỏ
            decimal calculatedSubtotal = dto.CartItems.Sum(item => item.Price * item.Qty);
            decimal discount = 0;

            // Xác thực mã giảm giá
            if (!string.IsNullOrWhiteSpace(dto.CouponCode))
            {
                string code = dto.CouponCode.Trim().ToUpper();
                if (code == "WELCOME10") discount = calculatedSubtotal * 0.1m;
                else if (code == "TECHSTYLE20") discount = calculatedSubtotal * 0.2m;
                else if (code == "KM50K" && calculatedSubtotal >= 200000) discount = 50000;
                else if (code == "KM500K" && calculatedSubtotal >= 2000000) discount = 500000;
            }

            decimal total = Math.Max(0, calculatedSubtotal - discount);

            // Xác định CustomerId
            string customerId = "Guest";
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    customerId = user.Id;
                }
            }

            // Tạo mã đơn hàng ngẫu nhiên (TS + YYYYMMDD + HHMMSS)
            var now = DateTime.Now;
            string orderNumber = "TS" + now.ToString("yyyyMMddHHmmss");

            var order = new Order
            {
                OrderNumber = orderNumber,
                CustomerId = customerId,
                CustomerName = dto.CustomerName.Trim(),
                Phone = dto.Phone.Trim(),
                Address = dto.Address.Trim(),
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Pending,
                Subtotal = calculatedSubtotal,
                Discount = discount,
                Total = total,
                PaymentMethod = dto.PaymentMethod,
                CouponCode = dto.CouponCode,
                ItemsJson = JsonSerializer.Serialize(dto.CartItems)
            };

            // Tăng SoldCount cho các sản phẩm đã mua
            foreach (var item in dto.CartItems)
            {
                var prod = await _db.Products.FindAsync(item.Id);
                if (prod != null)
                {
                    prod.SoldCount += item.Qty;
                }
            }

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, orderId = order.OrderNumber, message = "Đặt hàng thành công!" });
        }

        // POST: /api/orders/list
        // Cho phép nhận một danh sách mã đơn hàng từ localStorage để hiển thị đơn hàng cũ nếu là Khách vãng lai,
        // kết hợp với việc tải đơn hàng của User đã đăng nhập.
        [HttpPost("list")]
        public async Task<IActionResult> GetOrdersList([FromBody] OrderListRequest request)
        {
            try
            {
                var query = _db.Orders.AsQueryable();

                if (User.Identity?.IsAuthenticated == true)
                {
                    var user = await _userManager.GetUserAsync(User);
                    if (user != null)
                    {
                        var localNumbers = request?.OrderNumbers ?? new List<string>();
                        if (localNumbers.Any())
                        {
                            query = query.Where(o => o.CustomerId == user.Id || localNumbers.Contains(o.OrderNumber));
                        }
                        else
                        {
                            query = query.Where(o => o.CustomerId == user.Id);
                        }
                    }
                }
                else
                {
                    var localNumbers = request?.OrderNumbers ?? new List<string>();
                    if (localNumbers.Any())
                    {
                        query = query.Where(o => localNumbers.Contains(o.OrderNumber));
                    }
                    else
                    {
                        // Không đăng nhập + không có số đơn -> trả rỗng
                        return Ok(new { success = true, orders = new List<object>(), totalSpent = 0, points = 0, membershipTier = "Thành viên Bạc" });
                    }
                }

                var orders = await query.OrderByDescending(o => o.OrderDate).ToListAsync();


            var result = orders.Select(o => new
            {
                id = o.OrderNumber,
                createdAt = o.OrderDate,
                status = o.Status.ToString().ToLower(),
                customerName = o.CustomerName,
                customerPhone = o.Phone,
                customerAddress = o.Address,
                total = o.Total,
                paymentMethod = o.PaymentMethod,
                items = JsonSerializer.Deserialize<List<CartItemDto>>(o.ItemsJson) ?? new List<CartItemDto>()
            }).ToList();

            // Tính tổng tiền tích lũy và hạng thành viên nếu đăng nhập
            decimal totalSpent = 0;
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    // Tổng chi tiêu của các đơn hàng đã hoàn thành (Delivered)
                    totalSpent = await _db.Orders
                        .Where(o => o.CustomerId == user.Id && o.Status == OrderStatus.Delivered)
                        .SumAsync(o => o.Total);
                }
            }

            // Quy đổi điểm: 1% chi tiêu (ví dụ 10,000đ được 1 điểm = 100 điểm cho 1,000,000đ)
            int points = (int)(totalSpent / 10000m);
            string membershipTier = "Thành viên Bạc";
            if (totalSpent >= 50000000) membershipTier = "Thành viên Kim Cương";
            else if (totalSpent >= 15000000) membershipTier = "Thành viên Vàng";

            return Ok(new
            {
                success = true,
                orders = result,
                totalSpent = totalSpent,
                points = points,
                membershipTier = membershipTier
            });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi tải đơn hàng: " + ex.Message });
            }
        }

        // GET: /api/orders/detail/{orderNumber}
        [HttpGet("detail/{orderNumber}")]
        public async Task<IActionResult> GetOrderDetail(string orderNumber)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
            if (order == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy đơn hàng." });
            }

            var items = JsonSerializer.Deserialize<List<CartItemDto>>(order.ItemsJson) ?? new List<CartItemDto>();

            return Ok(new
            {
                success = true,
                id = order.OrderNumber,
                createdAt = order.OrderDate,
                status = order.Status.ToString().ToLower(),
                customerName = order.CustomerName,
                customerPhone = order.Phone,
                customerAddress = order.Address,
                subtotal = order.Subtotal,
                discount = order.Discount,
                total = order.Total,
                paymentMethod = order.PaymentMethod,
                couponCode = order.CouponCode,
                items = items
            });
        }

        // POST: /api/orders/reorder/{orderNumber}
        [HttpPost("reorder/{orderNumber}")]
        public async Task<IActionResult> Reorder(string orderNumber)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
            if (order == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy đơn hàng cũ." });
            }

            var items = JsonSerializer.Deserialize<List<CartItemDto>>(order.ItemsJson) ?? new List<CartItemDto>();
            return Ok(new { success = true, items = items });
        }

        // POST: /api/orders/cancel/{orderNumber}
        [HttpPost("cancel/{orderNumber}")]
        public async Task<IActionResult> CancelOrder(string orderNumber)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
            if (order == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy đơn hàng." });
            }

            if (order.Status != OrderStatus.Pending)
            {
                return BadRequest(new { success = false, message = "Chỉ có thể hủy đơn hàng ở trạng thái Chờ xác nhận." });
            }

            order.Status = OrderStatus.Cancelled;
            await _db.SaveChangesAsync();

            return Ok(new { success = true, message = "Đã hủy đơn hàng thành công." });
        }
    }

    public class CouponRequest
    {
        public string Code { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
    }

    public class CreateOrderDto
    {
        public string CustomerName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = "COD";
        public string CouponCode { get; set; } = string.Empty;
        public List<CartItemDto> CartItems { get; set; } = new List<CartItemDto>();
    }

    public class CartItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public int Qty { get; set; }
    }

    public class OrderListRequest
    {
        public List<string> OrderNumbers { get; set; } = new List<string>();
    }
}
