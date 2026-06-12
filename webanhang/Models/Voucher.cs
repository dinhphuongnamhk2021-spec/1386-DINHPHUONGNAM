using System;
using System.ComponentModel.DataAnnotations;

namespace webanhang.Models
{
    public class Voucher
    {
        public int Id { get; set; }

        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty; // e.g., "SPRING2024"

        [Range(0, 100)]
        public decimal DiscountPercent { get; set; } // 0‑100 %

        public DateTime? ExpirationDate { get; set; } // null = never expires

        public bool IsActive => !ExpirationDate.HasValue || ExpirationDate > DateTime.UtcNow;
    }
}
