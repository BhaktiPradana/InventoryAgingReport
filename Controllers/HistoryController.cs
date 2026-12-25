using InventoryDashboard.Data;
using InventoryDashboard.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace InventoryDashboard.Controllers
{
    [Authorize]
    public class HistoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HistoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var history = await _context.UploadHistory
                .OrderByDescending(h => h.UploadTimestamp)
                .ToListAsync();
            var groupedHistory = history
                .GroupBy(h => h.UploadTimestamp.ToString("MMMM yyyy", CultureInfo.InvariantCulture))
                .Select(g => new HistoryGroupViewModel
                {
                    MonthYear = g.Key,
                    Uploads = g.ToList()
                })
                .ToList();

            return View(groupedHistory);
        }
    }
}
