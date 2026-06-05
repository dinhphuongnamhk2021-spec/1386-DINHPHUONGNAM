using webanhang.Models;
using webanhang.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;

namespace webanhang.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class ProductController : Controller
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;

        public ProductController(IProductRepository productRepository, ICategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        // Hiển thị danh sách sản phẩm dành cho Admin
        public async Task<IActionResult> Index()
        {
            var products = await _productRepository.GetAllAsync();
            return View(products);
        }

        // Hiển thị form thêm sản phẩm mới
        public async Task<IActionResult> Add()
        {
            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View();
        }

        // Xử lý thêm sản phẩm mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(Product product, IFormFile? productImage, List<IFormFile>? alternativeImages)
        {
            ModelState.Remove("ImageUrl");

            // Validate main product image
            if (productImage != null)
            {
                var (isValid, errorMessage) = ValidateImage(productImage);
                if (!isValid)
                {
                    ModelState.AddModelError("ImageUrl", errorMessage);
                }
            }

            // Validate alternative images
            if (alternativeImages != null && alternativeImages.Any())
            {
                foreach (var file in alternativeImages)
                {
                    var (isValid, errorMessage) = ValidateImage(file);
                    if (!isValid)
                    {
                        ModelState.AddModelError("", $"Ảnh bổ sung '{file.FileName}': {errorMessage}");
                    }
                }
            }

            if (ModelState.IsValid)
            {
                // Save main product image
                if (productImage != null)
                {
                    product.ImageUrl = await SaveImageAsync(productImage);
                }
                else
                {
                    // Fallback to placeholder if no image provided
                    product.ImageUrl = "https://images.unsplash.com/photo-1523275335684-37898b6baf30?q=80&w=800&auto=format&fit=crop";
                }

                // Save alternative images
                if (alternativeImages != null && alternativeImages.Any())
                {
                    product.AlternativeImages = new List<string>();
                    foreach (var file in alternativeImages)
                    {
                        var filePath = await SaveImageAsync(file);
                        product.AlternativeImages.Add(filePath);
                    }
                }

                await _productRepository.AddAsync(product);
                TempData["SuccessMessage"] = "Đã thêm sản phẩm thành công!";
                return RedirectToAction(nameof(Index));
            }

            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // Hiển thị form cập nhật sản phẩm
        public async Task<IActionResult> Update(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // Xử lý cập nhật sản phẩm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, Product product, IFormFile? productImage, List<IFormFile>? alternativeImages)
        {
            ModelState.Remove("ImageUrl");

            // Validate main product image
            if (productImage != null)
            {
                var (isValid, errorMessage) = ValidateImage(productImage);
                if (!isValid)
                {
                    ModelState.AddModelError("ImageUrl", errorMessage);
                }
            }

            // Validate alternative images
            if (alternativeImages != null && alternativeImages.Any())
            {
                foreach (var file in alternativeImages)
                {
                    var (isValid, errorMessage) = ValidateImage(file);
                    if (!isValid)
                    {
                        ModelState.AddModelError("", $"Ảnh bổ sung '{file.FileName}': {errorMessage}");
                    }
                }
            }

            if (id != product.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                var existingProduct = await _productRepository.GetByIdAsync(id);
                if (existingProduct == null)
                    return NotFound();

                // Handle main image update
                if (productImage != null)
                {
                    product.ImageUrl = await SaveImageAsync(productImage);
                }
                else
                {
                    product.ImageUrl = existingProduct.ImageUrl;
                }

                // Handle alternative images update
                if (alternativeImages != null && alternativeImages.Any())
                {
                    product.AlternativeImages = new List<string>();
                    foreach (var file in alternativeImages)
                    {
                        var filePath = await SaveImageAsync(file);
                        product.AlternativeImages.Add(filePath);
                    }
                }
                else
                {
                    product.AlternativeImages = existingProduct.AlternativeImages;
                }

                existingProduct.Name = product.Name;
                existingProduct.Price = product.Price;
                existingProduct.Description = product.Description;
                existingProduct.CategoryId = product.CategoryId;
                existingProduct.ImageUrl = product.ImageUrl;
                existingProduct.AlternativeImages = product.AlternativeImages;

                await _productRepository.UpdateAsync(existingProduct);
                TempData["SuccessMessage"] = "Đã cập nhật sản phẩm thành công!";
                return RedirectToAction(nameof(Index));
            }

            var categories = await _categoryRepository.GetAllAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // Hiển thị form xác nhận xóa sản phẩm
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
                return NotFound();
            return View(product);
        }

        // Xử lý xóa sản phẩm
        [HttpPost, ActionName("DeleteConfirmed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _productRepository.DeleteAsync(id);
            TempData["SuccessMessage"] = "Đã xóa sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }

        // --- Helper Methods for File Verification and Handling ---

        private (bool IsValid, string ErrorMessage) ValidateImage(IFormFile file)
        {
            // 1. Check format extension
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var extension = Path.GetExtension(file.FileName).ToLower();

            if (!allowedExtensions.Contains(extension))
            {
                return (false, "Chỉ chấp nhận các định dạng tệp hình ảnh: .jpg, .jpeg, .png, .gif, .webp.");
            }

            // 2. Check content-type signature roughly
            if (!file.ContentType.StartsWith("image/"))
            {
                return (false, "Tệp được chọn không phải là hình ảnh hợp lệ.");
            }

            // 3. Check file size (2 MB limit)
            const long maxFileSize = 2 * 1024 * 1024; // 2 Megabytes
            if (file.Length > maxFileSize)
            {
                return (false, "Dung lượng tệp hình ảnh không được vượt quá 2MB.");
            }

            return (true, string.Empty);
        }

        private async Task<string> SaveImageAsync(IFormFile file)
        {
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");

            // Ensure folder exists
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            // Generate clean unique filename
            var uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(file.FileName);
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return "/images/" + uniqueFileName;
        }
    }
}
