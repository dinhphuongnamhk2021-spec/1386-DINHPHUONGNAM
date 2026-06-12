using System;
using webanhang.Data;
using System.ComponentModel.DataAnnotations;

namespace webanhang.Models
{
    public class Order
    {
        public int Id { get; set; }

        public string OrderNumber { get; set; } = string.Empty; // Mã đơn hàng dạng TS...

        [Required]
        public string CustomerId { get; set; } = string.Empty; // FK to AspNetUsers

        [Required(ErrorMessage = "Họ tên người nhận là bắt buộc.")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại là bắt buộc.")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Địa chỉ nhận hàng là bắt buộc.")]
        public string Address { get; set; } = string.Empty;

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        public decimal Subtotal { get; set; }

        public decimal Discount { get; set; }

        public decimal Total { get; set; }

        public string PaymentMethod { get; set; } = "COD"; // CreditCard, EWallet, BankTransfer, COD

        public string CouponCode { get; set; } = string.Empty;

        public string ItemsJson { get; set; } = string.Empty; // Lưu danh sách sản phẩm dạng JSON string
    }
}
