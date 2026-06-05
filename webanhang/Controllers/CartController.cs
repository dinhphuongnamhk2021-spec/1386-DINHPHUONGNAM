using Microsoft.AspNetCore.Mvc;

namespace webanhang.Controllers
{
    public class CartController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
