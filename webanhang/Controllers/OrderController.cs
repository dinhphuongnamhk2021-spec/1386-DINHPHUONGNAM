using Microsoft.AspNetCore.Mvc;

namespace webanhang.Controllers
{
    public class OrderController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Detail(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return RedirectToAction(nameof(Index));
            }
            ViewBag.OrderId = id;
            return View();
        }

        public IActionResult Messages()
        {
            return View();
        }

        public IActionResult Help()
        {
            return View();
        }
    }
}
