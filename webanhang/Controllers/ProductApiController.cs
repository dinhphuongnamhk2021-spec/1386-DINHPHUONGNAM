using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using webanhang.Models;
using webanhang.Repositories;

namespace webanhang.Controllers
{
    [ApiController]
    [Route("api/products")]
    public class ProductApiController : ControllerBase
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProductApiController(IProductRepository productRepository, ICategoryRepository categoryRepository, ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _db = db;
            _userManager = userManager;
        }

        // GET: api/products
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] int? categoryId)
        {
            var products = await _productRepository.GetAllAsync();
            
            if (!string.IsNullOrWhiteSpace(search))
            {
                products = products.Where(p => p.Name.Contains(search, System.StringComparison.OrdinalIgnoreCase));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                products = products.Where(p => p.CategoryId == categoryId.Value);
            }

            // Map to clean DTO or anonymous object to avoid circular references with Category/Images
            var result = products.Select(p => new
            {
                p.Id,
                p.Name,
                p.Price,
                p.Description,
                p.CategoryId,
                CategoryName = p.Category?.Name ?? "Chưa phân loại",
                p.ImageUrl,
                p.AlternativeImages,
                p.SoldCount
            });

            return Ok(result);
        }

        // GET: api/products/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound(new { message = $"Không tìm thấy sản phẩm có ID = {id}" });
            }

            var result = new
            {
                product.Id,
                product.Name,
                product.Price,
                product.Description,
                product.CategoryId,
                CategoryName = product.Category?.Name ?? "Chưa phân loại",
                product.ImageUrl,
                product.AlternativeImages,
                product.SoldCount,
                Images = product.Images?.Select(img => new { img.Id, img.Url }),
                Reviews = product.Reviews?.Select(r => new
                {
                    r.Id,
                    r.CustomerName,
                    r.Rating,
                    r.Comment,
                    CreatedAt = r.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")
                })
            };

            return Ok(result);
        }

        // POST: api/products
        [HttpPost]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Create([FromBody] Product product)
        {
            // Remove navigation properties from model state validation
            ModelState.Remove(nameof(product.Category));
            ModelState.Remove(nameof(product.Images));
            ModelState.Remove(nameof(product.Reviews));

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var category = await _categoryRepository.GetByIdAsync(product.CategoryId);
            if (category == null)
            {
                return BadRequest(new { message = $"Không tồn tại danh mục có ID = {product.CategoryId}" });
            }

            // Set default placeholder if ImageUrl is null
            if (string.IsNullOrWhiteSpace(product.ImageUrl))
            {
                product.ImageUrl = "https://images.unsplash.com/photo-1523275335684-37898b6baf30?q=80&w=800&auto=format&fit=crop";
            }

            await _productRepository.AddAsync(product);
            return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
        }

        // PUT: api/products/{id}
        [HttpPut("{id:int}")]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Update(int id, [FromBody] Product product)
        {
            if (id != product.Id)
            {
                return BadRequest(new { message = "ID sản phẩm không khớp." });
            }

            // Remove navigation properties from model state validation
            ModelState.Remove(nameof(product.Category));
            ModelState.Remove(nameof(product.Images));
            ModelState.Remove(nameof(product.Reviews));

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var existingProduct = await _productRepository.GetByIdAsync(id);
            if (existingProduct == null)
            {
                return NotFound(new { message = $"Không tìm thấy sản phẩm có ID = {id}" });
            }

            var category = await _categoryRepository.GetByIdAsync(product.CategoryId);
            if (category == null)
            {
                return BadRequest(new { message = $"Không tồn tại danh mục có ID = {product.CategoryId}" });
            }

            existingProduct.Name = product.Name;
            existingProduct.Price = product.Price;
            existingProduct.Description = product.Description;
            existingProduct.CategoryId = product.CategoryId;
            existingProduct.ImageUrl = string.IsNullOrWhiteSpace(product.ImageUrl) ? existingProduct.ImageUrl : product.ImageUrl;
            existingProduct.AlternativeImages = product.AlternativeImages ?? existingProduct.AlternativeImages;

            await _productRepository.UpdateAsync(existingProduct);
            return Ok(existingProduct);
        }

        // DELETE: api/products/{id}
        [HttpDelete("{id:int}")]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            var existingProduct = await _productRepository.GetByIdAsync(id);
            if (existingProduct == null)
            {
                return NotFound(new { message = $"Không tìm thấy sản phẩm có ID = {id}" });
            }

            await _productRepository.DeleteAsync(id);
            return Ok(new { message = "Xóa sản phẩm thành công." });
        }

        // POST: api/products/{id}/reviews
        [HttpPost("{id:int}/reviews")]
        public async Task<IActionResult> AddReview(int id, [FromBody] AddReviewDto dto)
        {
            if (dto == null || dto.Rating < 1 || dto.Rating > 5 || string.IsNullOrWhiteSpace(dto.Comment))
                return BadRequest(new { success = false, message = "Dữ liệu đánh giá không hợp lệ." });

            var product = await _db.Products.FindAsync(id);
            if (product == null)
                return NotFound(new { success = false, message = "Không tìm thấy sản phẩm." });

            string customerName = dto.CustomerName?.Trim() ?? "Khách hàng";
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                    customerName = user.FullName;
            }

            var review = new Review
            {
                ProductId = id,
                CustomerName = customerName,
                Rating = dto.Rating,
                Comment = dto.Comment.Trim(),
                CreatedAt = DateTime.Now
            };

            _db.Set<Review>().Add(review);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, message = "Cảm ơn bạn đã đánh giá!", customerName = customerName });
        }

        // GET: api/products/{id}/reviews
        [HttpGet("{id:int}/reviews")]
        public async Task<IActionResult> GetReviews(int id)
        {
            var reviews = await _db.Set<Review>()
                .Where(r => r.ProductId == id)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new { r.Id, r.CustomerName, r.Rating, r.Comment, CreatedAt = r.CreatedAt.ToString("dd/MM/yyyy") })
                .ToListAsync();
            return Ok(reviews);
        }
    }

    public class AddReviewDto
    {
        public string? CustomerName { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
    }
}
