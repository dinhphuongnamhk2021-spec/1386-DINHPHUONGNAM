using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace webanhang.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }
        [Required]
        public string SenderId { get; set; } = string.Empty; // FK to AspNetUsers
        public string SenderName { get; set; } = string.Empty;
        [Required]
        public string Message { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public bool IsAdmin { get; set; }
    }
}
