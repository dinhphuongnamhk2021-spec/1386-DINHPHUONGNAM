// Areas/Admin/Controllers/SettingsController.cs
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.IO;
using System.Text.Json;
using webanhang.Models;

namespace webanhang.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.Role_Admin)]
    public class SettingsController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;
        private const string SettingsSection = "Payment";
        private const string QrKey = "QrUrl";

        public SettingsController(IConfiguration configuration, IWebHostEnvironment env)
        {
            _configuration = configuration;
            _env = env;
        }

        // GET: /Admin/Settings/PaymentQr
        public IActionResult PaymentQr()
        {
            var model = new PaymentQrViewModel
            {
                QrUrl = _configuration.GetSection("Payment").GetValue<string>(QrKey) ?? string.Empty
            };
            return View(model);
        }

        // POST: /Admin/Settings/PaymentQr
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PaymentQr(PaymentQrViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Load appsettings.json file path
            var rootPath = _env.ContentRootPath;
            var appSettingsPath = Path.Combine(rootPath, "appsettings.json");
            var json = System.IO.File.ReadAllText(appSettingsPath);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement.Clone();

            // Build a mutable dictionary
            var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(json);
            if (dict == null) dict = new();
            if (!dict.ContainsKey("Payment")) dict["Payment"] = new Dictionary<string, string>();
            var paymentDict = dict["Payment"] as Dictionary<string, string> ?? new Dictionary<string, string>();
            paymentDict[QrKey] = model.QrUrl;
            dict["Payment"] = paymentDict;

            var options = new JsonSerializerOptions { WriteIndented = true };
            var newJson = JsonSerializer.Serialize(dict, options);
            System.IO.File.WriteAllText(appSettingsPath, newJson);

            TempData["Success"] = "Cập nhật URL QR thành công.";
            return RedirectToAction(nameof(PaymentQr));
        }
    }

    public class PaymentQrViewModel
    {
        [Required]
        [Url]
        [Display(Name = "URL QR Thanh toán")]
        public string QrUrl { get; set; } = string.Empty;
    }
}
