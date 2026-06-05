using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using webanhang.Models;
using webanhang.Data;

namespace webanhang.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = SD.Role_Admin)]
public class OrderAdminController : Controller
{
    private readonly ApplicationDbContext _db;
    public OrderAdminController(ApplicationDbContext db) => _db = db;

    // GET: /Admin/OrderAdmin
    public IActionResult Index()
    {
        var orders = _db.Orders.OrderByDescending(o => o.OrderDate).ToList();
        return View(orders);
    }

    // POST: /Admin/OrderAdmin/Confirm/5
    [HttpPost]
    public async Task<IActionResult> Confirm(int id)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order == null) return NotFound();
        order.Status = OrderStatus.Confirmed;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
