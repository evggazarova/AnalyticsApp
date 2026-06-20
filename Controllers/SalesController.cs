using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SalesAnalyticsApp.Data;
using SalesAnalyticsApp.Models;

namespace SalesAnalyticsApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SalesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IOptions<AppSettings> _appSettings;

        // Внедряем IOptions в контроллер
        public SalesController(AppDbContext context, IOptions<AppSettings> appSettings)
        {
            _context = context;
            _appSettings = appSettings;
        }

        // --- НОВЫЙ МАРШРУТ ДЛЯ ПРОВЕРКИ КОНФИГУРАЦИИ ---
        [HttpGet("config/info")]
        public IActionResult GetConfigInfo()
        {
            return Ok(new
            {
                appName = _appSettings.Value.AppName,
                version = _appSettings.Value.Version,
                environment = _appSettings.Value.Environment,
                emailSender = _appSettings.Value.Email.Sender
            });
        }

        // GET: api/sales
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var sales = await _context.Sales.ToListAsync();
            return Ok(sales);
        }

        // POST: api/sales (С ВАЛИДАЦИЕЙ)
        [HttpPost]
        public async Task<IActionResult> Add([FromBody] Sale sale)
        {
            if (sale.Date > DateTime.Now.Date)
                return BadRequest(new { error = "Дата не может быть в будущем" });

            if (sale.Quantity <= 0)
                return BadRequest(new { error = "Количество должно быть больше 0" });

            if (sale.Price <= 0)
                return BadRequest(new { error = "Цена должна быть больше 0" });

            if (string.IsNullOrWhiteSpace(sale.ProductName))
                return BadRequest(new { error = "Название товара обязательно" });

            _context.Sales.Add(sale);
            await _context.SaveChangesAsync();
            return Ok(sale);
        }

        // DELETE: api/sales/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var sale = await _context.Sales.FindAsync(id);
            if (sale == null)
                return NotFound(new { error = "Запись не найдена" });

            _context.Sales.Remove(sale);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Запись удалена" });
        }

        // GET: api/sales/stats
        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var sales = await _context.Sales.ToListAsync();

            if (!sales.Any())
            {
                return Ok(new
                {
                    totalRevenue = 0,
                    lastWeekRevenue = 0,
                    forecast = 0,
                    topProducts = new List<object>(),
                    dailyRevenue = new List<object>()
                });
            }

            var totalRevenue = sales.Sum(s => s.Total);
            var lastWeekRevenue = sales.Where(s => s.Date >= DateTime.Now.AddDays(-7)).Sum(s => s.Total);
            var last3WeeksAvg = sales.Where(s => s.Date >= DateTime.Now.AddDays(-21)).Sum(s => s.Total) / 3;
            var forecast = Math.Round(last3WeeksAvg, 2);

            var topProducts = sales
                .GroupBy(s => s.ProductName)
                .Select(g => new { Product = g.Key, Total = g.Sum(s => s.Total) })
                .OrderByDescending(x => x.Total)
                .Take(5)
                .ToList();

            var dailyRevenue = new List<object>();
            for (int i = 13; i >= 0; i--)
            {
                var date = DateTime.Now.AddDays(-i).Date;
                var revenue = sales.Where(s => s.Date.Date == date).Sum(s => s.Total);
                dailyRevenue.Add(new { Date = date.ToString("dd/MM"), Revenue = revenue });
            }

            return Ok(new
            {
                totalRevenue,
                lastWeekRevenue,
                forecast,
                topProducts,
                dailyRevenue
            });
        }

        // GET: api/sales/detailed-stats
        [HttpGet("detailed-stats")]
        public async Task<IActionResult> GetDetailedStats()
        {
            var sales = await _context.Sales.ToListAsync();

            if (!sales.Any())
            {
                return Ok(new
                {
                    mean = 0,
                    median = 0,
                    variance = 0,
                    stdDev = 0,
                    min = 0,
                    max = 0,
                    count = 0
                });
            }

            var dailyRevenue = sales
                .GroupBy(s => s.Date.Date)
                .Select(g => g.Sum(s => s.Total))
                .ToList();

            var sorted = dailyRevenue.OrderBy(x => x).ToList();
            var n = sorted.Count;

            var mean = (double)dailyRevenue.Average();

            double median;
            if (n % 2 == 0)
                median = (double)((sorted[n / 2 - 1] + sorted[n / 2]) / 2.0m);
            else
                median = (double)sorted[n / 2];

            var variance = dailyRevenue
                .Select(x => Math.Pow((double)(x - (decimal)mean), 2))
                .Average();

            var stdDev = Math.Sqrt(variance);
            var min = (double)sorted.First();
            var max = (double)sorted.Last();

            return Ok(new
            {
                mean = Math.Round(mean, 2),
                median = Math.Round(median, 2),
                variance = Math.Round(variance, 2),
                stdDev = Math.Round(stdDev, 2),
                min = Math.Round(min, 2),
                max = Math.Round(max, 2),
                count = n
            });
        }

        // GET: api/sales/forecast-data
        [HttpGet("forecast-data")]
        public async Task<IActionResult> GetForecastData()
        {
            var sales = await _context.Sales.ToListAsync();

            if (!sales.Any())
                return Ok(new { actual = new List<object>(), forecast = new List<object>() });

            var actualData = new List<object>();
            for (int i = 13; i >= 0; i--)
            {
                var date = DateTime.Now.AddDays(-i).Date;
                var revenue = sales.Where(s => s.Date.Date == date).Sum(s => s.Total);
                actualData.Add(new { Date = date.ToString("dd/MM"), Revenue = revenue });
            }

            var forecastData = new List<object>();
            var last3WeeksAvg = sales.Where(s => s.Date >= DateTime.Now.AddDays(-21)).Sum(s => s.Total) / 3;
            var forecastValue = Math.Round(last3WeeksAvg / 7, 2);

            for (int i = 1; i <= 7; i++)
            {
                var date = DateTime.Now.AddDays(i).Date;
                forecastData.Add(new { Date = date.ToString("dd/MM"), Revenue = forecastValue });
            }

            return Ok(new { actual = actualData, forecast = forecastData });
        }
    }
}