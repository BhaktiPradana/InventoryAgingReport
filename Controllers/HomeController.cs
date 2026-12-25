using InventoryDashboard.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryDashboard.Models.ViewModels;
using InventoryDashboard.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<HomeController> _logger;

    public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index(DateTime? date)
    {
        try
        {
            var viewModel = new DashboardViewModel();
            DateTime filterDate;

            var latestUploadRecord = await _context.UploadHistory
                .OrderByDescending(h => h.UploadTimestamp)
                .FirstOrDefaultAsync();

            var latestUploadDate = latestUploadRecord?.UploadTimestamp.Date;

            if (date.HasValue)
            {
                filterDate = date.Value.Date;
            }
            else
            {
                filterDate = latestUploadDate ?? DateTime.Today.Date;
            }

            viewModel.LastUpdate = latestUploadRecord?.UploadTimestamp;
            DateTime filterDateStart = filterDate;
            DateTime filterDateEnd = filterDate.AddDays(1);

            viewModel.FilterDate = filterDate;

            var inventoryItems = await _context.InventoryData
                .Where(d => d.UploadTimestamp >= filterDateStart && d.UploadTimestamp < filterDateEnd)
                .ToListAsync();

            if (!inventoryItems.Any())
            {
                viewModel.TotalInventoryValue = 0;
                viewModel.TotalQuantity = 0;
                _logger.LogWarning("InventoryData is empty for date: {Date}", filterDate.ToShortDateString());
                return View(viewModel);
            }

            viewModel.TotalQuantity = inventoryItems.Sum(d => d.Quantity);
            viewModel.TotalInventoryValue = inventoryItems.Sum(d => d.Amount);

            var agingSummaries = inventoryItems
                .GroupBy(d =>
                    d.DaysOld <= 30 ? "< 30 Days" :
                    d.DaysOld <= 60 ? "31-60 Days" :
                    d.DaysOld <= 90 ? "61-90 Days" :
                    "> 90 Days"
                )
                .Select(g => new AgingSummary
                {
                    Bracket = g.Key,
                    TotalAmount = g.Sum(d => d.Amount),
                    TotalQuantity = g.Sum(d => d.Quantity),
                    ItemCount = g.Count()
                })
                .OrderBy(g => g.Bracket == "< 30 Days" ? 1 :
                              g.Bracket == "31-60 Days" ? 2 :
                              g.Bracket == "61-90 Days" ? 3 : 4)
                .ToList();

            viewModel.AgingSummaries = agingSummaries;
            viewModel.AgingBrackets = agingSummaries.Select(a => a.Bracket).ToList();
            viewModel.AgingAmounts = agingSummaries.Select(a => a.TotalAmount).ToList();

            viewModel.BinCodeSummaries = inventoryItems
                .GroupBy(d => d.BinCode ?? "N/A")
                .Select(g => new BinCodeSummary
                {
                    BinCode = g.Key,
                    TotalAmount = g.Sum(d => d.Amount),
                    TotalQuantity = g.Sum(d => d.Quantity)
                })
                .OrderByDescending(b => b.TotalQuantity)
                .Take(10)
                .ToList();

            var topParts = inventoryItems
                .GroupBy(d => d.ItemNo)
                .Select(g => new
                {
                    ItemNo = g.Key,
                    TotalAmount = g.Sum(d => d.Amount),
                    BinCodes = g.Where(d => d.BinCode != null).Select(d => d.BinCode).Distinct().ToList()
                })
                .OrderByDescending(x => x.TotalAmount)
                .Take(10)
                .ToList();

            viewModel.TopPartLabels = topParts.Select(p => p.ItemNo ?? "N/A").ToList();
            viewModel.TopPartValues = topParts.Select(p => p.TotalAmount).ToList();
            viewModel.TopPartBinCodes = topParts.Select(p => string.Join(", ", p.BinCodes.Take(3)) + (p.BinCodes.Count > 3 ? "..." : "")).ToList();

            var projectSummariesQuery = _context.InventoryData
                .Where(d => d.UploadTimestamp >= filterDateStart && d.UploadTimestamp < filterDateEnd)
                .AsQueryable();

            viewModel.ProjectSummaries = await projectSummariesQuery
                .GroupJoin(
                    _context.CustomerMaster,
                    inventory => inventory.CustomerCode,
                    master => master.CustomerCode,
                    (inventory, masters) => new { Inventory = inventory, Masters = masters }
                )
                .SelectMany(
                    joined => joined.Masters.DefaultIfEmpty(),
                    (joined, master) => new { Joined = joined, Master = master }
                )

                .GroupBy(j => new
                {

                    Code = j.Joined.Inventory.CustomerCode ?? "Uncategorized",

                    Name = j.Master.CustomerName ?? "Uncategorized"
                })
                .Select(g => new ProjectSummary
                {
                    CustomerCode = g.Key.Code,
                    CustomerName = g.Key.Name,
                    TotalAmount = g.Sum(d => d.Joined.Inventory.Amount),
                    TotalQuantity = g.Sum(d => d.Joined.Inventory.Quantity),
                    ItemCount = g.Count()
                })
                .OrderBy(p => p.CustomerCode)
                .ToListAsync();

            viewModel.AllInventoryItems = inventoryItems
                .OrderByDescending(d => d.Amount)
                .ToList();

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CRASH in HomeController.Index. Database error.");
            return View(new DashboardViewModel());
        }
    }
}
