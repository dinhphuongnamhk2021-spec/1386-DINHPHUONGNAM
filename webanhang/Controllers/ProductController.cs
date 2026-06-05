using webanhang.Models;
using webanhang.Repositories;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using System.Linq;

namespace webanhang.Controllers
{
    public class ProductController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;
        private const int PageSize = 12;

        public ProductController(IProductRepository productRepository, ICategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        // Hiển thị danh sách sản phẩm (có tìm kiếm + phân trang) cho khách hàng
        public async Task<IActionResult> Index(string? search, int categoryId = 0, int page = 1)
        {
            var allProducts = (await _productRepository.GetAllAsync()).ToList();
            var allCategories = (await _categoryRepository.GetAllAsync()).ToList();

            // Lọc theo tìm kiếm
            if (!string.IsNullOrWhiteSpace(search))
                allProducts = allProducts.Where(p => p.Name.Contains(search, System.StringComparison.OrdinalIgnoreCase)).ToList();

            // Lọc theo danh mục
            if (categoryId > 0)
                allProducts = allProducts.Where(p => p.CategoryId == categoryId).ToList();

            int totalProducts = allProducts.Count;
            int totalPages = (int)System.Math.Ceiling(totalProducts / (double)PageSize);
            var products = allProducts.Skip((page - 1) * PageSize).Take(PageSize).ToList();

            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.AllCategories = allCategories;
            ViewBag.TotalProducts = totalProducts;
            ViewBag.TotalPages = totalPages;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = PageSize;

            return View(products);
        }

        // Hiển thị thông tin chi tiết sản phẩm cho mọi người xem
        public async Task<IActionResult> Display(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            ViewBag.CategoryName = product.Category?.Name ?? "Chưa phân loại";
            return View(product);
        }
    }
}
