using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace webanhang.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên sản phẩm là bắt buộc.")]
        [StringLength(100, ErrorMessage = "Tên sản phẩm không quá 100 ký tự.")]
        public string Name { get; set; } = string.Empty;

        [Range(0.01, 999999999999.00, ErrorMessage = "Giá sản phẩm phải lớn hơn 0.")]
        [Required(ErrorMessage = "Giá sản phẩm là bắt buộc.")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Mô tả sản phẩm là bắt buộc.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Danh mục sản phẩm là bắt buộc.")]
        public int CategoryId { get; set; }

        public string? ImageUrl { get; set; }

        public List<string>? AlternativeImages { get; set; } = new List<string>();
        public List<ProductImage>? Images { get; set; }
        public Category? Category { get; set; }
        public int SoldCount { get; set; } = 0;
        public List<Review>? Reviews { get; set; }
    }
}
