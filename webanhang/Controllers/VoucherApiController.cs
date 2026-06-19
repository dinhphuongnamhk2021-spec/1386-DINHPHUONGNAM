using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using webanhang.Models;

namespace webanhang.Controllers
{
    [ApiController]
    [Route("api/vouchers")]
    public class VoucherApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public VoucherApiController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: api/vouchers (Admin only)
        [HttpGet]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> GetAll()
        {
            var vouchers = await _db.Vouchers.OrderByDescending(v => v.Id).ToListAsync();
            var result = vouchers.Select(v => new
            {
                v.Id,
                v.Code,
                v.DiscountPercent,
                v.ExpirationDate,
                v.IsActive
            });
            return Ok(result);
        }

        // GET: api/vouchers/{id} (Admin only)
        [HttpGet("{id:int}")]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> GetById(int id)
        {
            var voucher = await _db.Vouchers.FindAsync(id);
            if (voucher == null)
            {
                return NotFound(new { message = $"Không tìm thấy voucher có ID = {id}" });
            }

            var result = new
            {
                voucher.Id,
                voucher.Code,
                voucher.DiscountPercent,
                voucher.ExpirationDate,
                voucher.IsActive
            };
            return Ok(result);
        }

        // POST: api/vouchers (Admin only)
        [HttpPost]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Create([FromBody] Voucher voucher)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Normalize code to uppercase
            voucher.Code = voucher.Code.Trim().ToUpper();

            // Check duplicate code
            var exists = await _db.Vouchers.AnyAsync(v => v.Code == voucher.Code);
            if (exists)
            {
                return BadRequest(new { message = $"Mã giảm giá '{voucher.Code}' đã tồn tại." });
            }

            _db.Vouchers.Add(voucher);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = voucher.Id }, voucher);
        }

        // PUT: api/vouchers/{id} (Admin only)
        [HttpPut("{id:int}")]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Update(int id, [FromBody] Voucher voucher)
        {
            if (id != voucher.Id)
            {
                return BadRequest(new { message = "ID voucher không khớp." });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var existingVoucher = await _db.Vouchers.FindAsync(id);
            if (existingVoucher == null)
            {
                return NotFound(new { message = $"Không tìm thấy voucher có ID = {id}" });
            }

            // Normalize code to uppercase
            var newCode = voucher.Code.Trim().ToUpper();

            // Check duplicate code if code changed
            if (existingVoucher.Code != newCode)
            {
                var exists = await _db.Vouchers.AnyAsync(v => v.Code == newCode);
                if (exists)
                {
                    return BadRequest(new { message = $"Mã giảm giá '{newCode}' đã tồn tại." });
                }
                existingVoucher.Code = newCode;
            }

            existingVoucher.DiscountPercent = voucher.DiscountPercent;
            existingVoucher.ExpirationDate = voucher.ExpirationDate;

            _db.Vouchers.Update(existingVoucher);
            await _db.SaveChangesAsync();

            return Ok(existingVoucher);
        }

        // DELETE: api/vouchers/{id} (Admin only)
        [HttpDelete("{id:int}")]
        [Authorize(Roles = SD.Role_Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            var existingVoucher = await _db.Vouchers.FindAsync(id);
            if (existingVoucher == null)
            {
                return NotFound(new { message = $"Không tìm thấy voucher có ID = {id}" });
            }

            _db.Vouchers.Remove(existingVoucher);
            await _db.SaveChangesAsync();
            return Ok(new { message = "Xóa voucher thành công." });
        }
    }
}
