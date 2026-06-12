using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace webanhang.Models
{
    public class Message
    {
        [Key]
        public int Id { get; set; }

        // Người gửi tin nhắn
        [Required]
        public string SenderId { get; set; }
        [ForeignKey(nameof(SenderId))]
        public virtual ApplicationUser Sender { get; set; }

        // Người nhận tin nhắn (seller hoặc buyer)
        [Required]
        public string? ReceiverId { get; set; }
        [ForeignKey(nameof(ReceiverId))]
        public virtual ApplicationUser Receiver { get; set; }

        // Đơn hàng mà cuộc trò chuyện liên quan tới
        public int? OrderId { get; set; }
        [ForeignKey(nameof(OrderId))]
        public virtual Order? Order { get; set; }

        [Required]
        [MaxLength(2000)]
        public string Content { get; set; }

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; } = false;
    }
}
