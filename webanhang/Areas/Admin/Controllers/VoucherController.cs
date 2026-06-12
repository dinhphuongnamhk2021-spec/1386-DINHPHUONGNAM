using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using webanhang.Models;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace webanhang.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class VoucherController : Controller
    {
        private readonly ApplicationDbContext _db;
        public VoucherController(ApplicationDbContext db) => _db = db;

        // GET: /Admin/Voucher
        public async Task<IActionResult> Index() => View(await _db.Vouchers.OrderBy(v => v.Code).ToListAsync());

        // GET: /Admin/Voucher/Create
        public IActionResult Create() => View();

        // POST: /Admin/Voucher/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Voucher voucher)
        {
            if (ModelState.IsValid)
            {
                if (await _db.Vouchers.AnyAsync(v => v.Code == voucher.Code))
                {
                    ModelState.AddModelError(nameof(voucher.Code), "Mã voucher đã tồn tại.");
                    return View(voucher);
                }
                _db.Vouchers.Add(voucher);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(voucher);
        }

        // GET: /Admin/Voucher/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var voucher = await _db.Vouchers.FindAsync(id);
            if (voucher == null) return NotFound();
            return View(voucher);
        }

        // POST: /Admin/Voucher/Edit/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Voucher voucher)
        {
            if (id != voucher.Id) return BadRequest();
            if (ModelState.IsValid)
            {
                _db.Update(voucher);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(voucher);
        }

        // POST: /Admin/Voucher/Delete/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var voucher = await _db.Vouchers.FindAsync(id);
            if (voucher != null)
            {
                _db.Vouchers.Remove(voucher);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
