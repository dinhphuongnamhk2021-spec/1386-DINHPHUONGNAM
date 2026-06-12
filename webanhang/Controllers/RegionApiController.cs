using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace webanhang.Controllers
{
    [ApiController]
    [Route("api/regions")]
    public class RegionApiController : ControllerBase
    {
        private static readonly string DataPath = Path.Combine(Directory.GetCurrentDirectory(), "VietnamRegions.json");
        private static readonly Lazy<Dictionary<string, ProvinceData>> Regions = new(() =>
        {
            var json = System.IO.File.ReadAllText(DataPath);
            return JsonSerializer.Deserialize<Dictionary<string, ProvinceData>>(json) ?? new();
        });

        // GET: api/regions/provinces
        [HttpGet("provinces")]
        public IActionResult GetProvinces()
        {
            var result = Regions.Value.Select(p => new { code = p.Key, name = p.Value.name });
            return Ok(result);
        }

        // GET: api/regions/districts?province=HN
        [HttpGet("districts")]
        public IActionResult GetDistricts([FromQuery] string province)
        {
            if (!Regions.Value.TryGetValue(province, out var prov))
            {
                return NotFound(new { message = "Province not found" });
            }
            var result = prov.districts.Select(d => new { code = d.Key, name = d.Value.name });
            return Ok(result);
        }

        // GET: api/regions/wards?province=HN&district=HK
        [HttpGet("wards")]
        public IActionResult GetWards([FromQuery] string province, [FromQuery] string district)
        {
            if (!Regions.Value.TryGetValue(province, out var prov))
            {
                return NotFound(new { message = "Province not found" });
            }
            if (!prov.districts.TryGetValue(district, out var dist))
            {
                return NotFound(new { message = "District not found" });
            }
            var result = dist.wards;
            return Ok(result);
        }
    }

    // Supporting data structures matching the JSON shape
    public class ProvinceData
    {
        public string name { get; set; } = string.Empty;
        public Dictionary<string, DistrictData> districts { get; set; } = new();
    }

    public class DistrictData
    {
        public string name { get; set; } = string.Empty;
        public List<string> wards { get; set; } = new();
    }
}
