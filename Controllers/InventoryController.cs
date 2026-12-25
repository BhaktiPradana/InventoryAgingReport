using ClosedXML.Excel;
using InventoryDashboard.Data;
using InventoryDashboard.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryDashboard.Services;
using System.Security.Claims;

public class InventoryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IFtpService _ftpService;
    private readonly ILogger<InventoryController> _logger;

    public InventoryController(ApplicationDbContext context, IFtpService ftpService, ILogger<InventoryController> logger)
    {
        _context = context;
        _ftpService = ftpService;
        _logger = logger;
    }

    [Authorize]
    [HttpGet]
    public IActionResult Upload()
    {
        return View();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Upload(IFormFile excelFile)
    {
        if (excelFile == null || excelFile.Length == 0)
        {
            ViewBag.Error = "Mohon pilih file untuk di-upload.";
            return View();
        }

        string fileName = Path.GetFileName(excelFile.FileName);

        var expectedHeaders = new[]
        {
             "Customer Code", "Item No.", "Description", "Bin Code",
             "Quantity", "Unit Price", "Amount", "Days old", "Remarks"
        };
        List<InventoryData> inventoryItems = new List<InventoryData>();
        string localFolderPath = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");
        string localFilePath = Path.Combine(localFolderPath, fileName);
        Dictionary<string, string> customerMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            if (!Directory.Exists(localFolderPath))
            {
                Directory.CreateDirectory(localFolderPath);
            }
            using (var localStream = new FileStream(localFilePath, FileMode.Create))
            {
                await excelFile.CopyToAsync(localStream);
            }
            _logger.LogInformation("FTP Upload sukses: {FileName}", fileName);
            await _ftpService.UploadFileAsync(excelFile, fileName);

            using (var stream = excelFile.OpenReadStream())
            using (var workbook = new XLWorkbook(stream))
            {
                if (workbook.Worksheets.TryGetWorksheet("Customer-Code", out var customerCodeSheet))
                {
                    var customerRows = customerCodeSheet.RangeUsed().RowsUsed().Skip(1);
                    foreach (var row in customerRows)
                    {
                        string code = row.Cell(1).GetValue<string>().Trim();
                        string name = row.Cell(2).GetValue<string>().Trim();

                        if (!string.IsNullOrEmpty(code) && !customerMap.ContainsKey(code))
                        {

                            customerMap.Add(code, name);
                        }
                    }
                }
                else
                {
                    _logger.LogWarning("Sheet 'Customer-Code' tidak ditemukan. Validasi customer mungkin tidak optimal.");
                }

                if (!workbook.Worksheets.TryGetWorksheet("FG-BIN", out var worksheet))
                {
                    throw new Exception("File Excel tidak valid: Sheet 'FG-BIN' tidak ditemukan.");
                }
                var headerRow = worksheet.Row(2);
                for (int i = 0; i < expectedHeaders.Length; i++)
                {
                    string actualHeader = headerRow.Cell(i + 1).GetString();

                    if (!actualHeader.Trim().Equals(expectedHeaders[i], StringComparison.OrdinalIgnoreCase))
                    {
                        throw new Exception($"Header kolom tidak valid di Baris 2, Kolom ke-{i + 1}. Seharusnya '{expectedHeaders[i]}' tapi ditemukan '{actualHeader}'.");
                    }
                }
                var rows = worksheet.RangeUsed().RowsUsed().Skip(2);
                foreach (var row in rows)
                {
                    string customerCodeValue = row.Cell(1).GetValue<string>();

                    if (customerCodeValue.Trim().Equals("Total", StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }

                    row.Cell(5).TryGetValue(out int quantity);
                    row.Cell(6).TryGetValue(out decimal unitPrice);
                    row.Cell(7).TryGetValue(out decimal amount);
                    row.Cell(8).TryGetValue(out int daysOld);

                    inventoryItems.Add(new InventoryData
                    {
                        CustomerCode = customerCodeValue,
                        ItemNo = row.Cell(2).GetValue<string>(),
                        Description = row.Cell(3).GetValue<string>(),
                        BinCode = row.Cell(4).GetValue<string>(),
                        Quantity = quantity,
                        UnitPrice = unitPrice,
                        Amount = amount,
                        DaysOld = daysOld,
                        Remarks = row.Cell(9).GetValue<string>(),
                        UploadTimestamp = DateTime.Now
                    });
                }
            }
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var today = DateTime.Now.Date;

                    await _context.InventoryData
                        .Where(d => EF.Property<DateTime>(d, nameof(d.UploadTimestamp)).Date == today)
                        .ExecuteDeleteAsync();

                    await _context.InventoryData.AddRangeAsync(inventoryItems);

                    var historyLog = new UploadHistory
                    {
                        FileName = fileName,
                        UploadedBy = User.Identity.Name,
                        UploadTimestamp = DateTime.Now,
                        ItemCount = inventoryItems.Count
                    };
                    _context.UploadHistory.Add(historyLog);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    ViewBag.Success = $"File {fileName} successfully uploaded and saved for date {today.ToShortDateString()}!";
                }
                catch (Exception dbEx)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(dbEx, "Failed to process file to database. Transaction rolled back.");

                    if (dbEx.InnerException is Microsoft.Data.SqlClient.SqlException sqlEx && sqlEx.Number == 547)
                    {
                        ViewBag.Error = $"Failed to process file: Foreign Key Violation (Error 547). Ensure all Customer Codes in the file exist in the Customer Master table.";
                    }
                    else
                    {
                        ViewBag.Error = "Failed to process file to database. An unknown error occurred: " + dbEx.Message;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during upload. File: {FileName}", fileName);
            ViewBag.Error = "An error occurred: " + ex.Message;
        }

        return View();
    }
}
