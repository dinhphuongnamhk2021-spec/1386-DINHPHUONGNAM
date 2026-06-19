using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using webanhang.Models;
using webanhang.Repositories;

namespace webanhang.Controllers
{
    [ApiController]
    [Route("api/categories")]
    public class CategoryApiController : ControllerBase
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryApiController(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        // GET: api/categories
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var categories = await _categoryRepository.GetAllAsync();
            var result = categories.Select(c => new
            {
                c.Id,
                c.Name
            });
            return Ok(result);
        }

        // GET: api/categories/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
            {
                return NotFound(new { message = $"Không tìm thấy danh mục có ID = {id}" });
            }

            var result = new
            {
                category.Id,
                category.Name
            };
            return Ok(result);
        }

        // POST: api/categories
        [HttpPost]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Create([FromBody] Category category)
        {
            // Remove Products from validation to prevent bind errors
            ModelState.Remove(nameof(category.Products));

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await _categoryRepository.AddAsync(category);
            return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
        }

        // PUT: api/categories/{id}
        [HttpPut("{id:int}")]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Update(int id, [FromBody] Category category)
        {
            if (id != category.Id)
            {
                return BadRequest(new { message = "ID danh mục không khớp." });
            }

            ModelState.Remove(nameof(category.Products));

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var existingCategory = await _categoryRepository.GetByIdAsync(id);
            if (existingCategory == null)
            {
                return NotFound(new { message = $"Không tìm thấy danh mục có ID = {id}" });
            }

            existingCategory.Name = category.Name;
            await _categoryRepository.UpdateAsync(existingCategory);

            return Ok(existingCategory);
        }

        // DELETE: api/categories/{id}
        [HttpDelete("{id:int}")]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            var existingCategory = await _categoryRepository.GetByIdAsync(id);
            if (existingCategory == null)
            {
                return NotFound(new { message = $"Không tìm thấy danh mục có ID = {id}" });
            }

            await _categoryRepository.DeleteAsync(id);
            return Ok(new { message = "Xóa danh mục thành công." });
        }
    }
}
