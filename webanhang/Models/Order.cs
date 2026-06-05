using System;
using webanhang.Data;
using System.ComponentModel.DataAnnotations;

namespace webanhang.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        public string CustomerId { get; set; } = string.Empty; // FK to AspNetUsers

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public OrderStatus Status { get; set; } = OrderStatus.Pending; // Pending, Confirmed, Shipped, Cancelled
    }
}
