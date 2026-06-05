using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace webanhang.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "Họ và tên là bắt buộc.")]
        public string FullName { get; set; } = string.Empty;

        public string? Address { get; set; }
        public string? Age { get; set; }
    }
}
