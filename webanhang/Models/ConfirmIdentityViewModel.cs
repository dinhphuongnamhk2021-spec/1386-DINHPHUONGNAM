using System.ComponentModel.DataAnnotations;

namespace webanhang.Models
{
    public class ConfirmIdentityViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string FullName { get; set; } = string.Empty;
    }
}
