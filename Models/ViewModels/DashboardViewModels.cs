using InventoryDashboard.Models;

namespace InventoryDashboard.Models.ViewModels
{
    public class DashboardViewModel
    {

        public decimal TotalInventoryValue { get; set; }
        public int TotalQuantity { get; set; }
        public DateTime? LastUpdate { get; set; }
        public DateTime FilterDate { get; set; }

        public List<string> AgingBrackets { get; set; }
        public List<decimal> AgingAmounts { get; set; }
        public List<string> TopPartLabels { get; set; }
        public List<decimal> TopPartValues { get; set; }
        public List<AgingSummary> AgingSummaries { get; set; }
        public List<BinCodeSummary> BinCodeSummaries { get; set; }
        public List<ProjectSummary> ProjectSummaries { get; set; }
        public List<InventoryData> AllInventoryItems { get; set; }
        public List<string>? TopPartBinCodes { get; set; }
        public DashboardViewModel()
        {
            AgingBrackets = new List<string>();
            AgingAmounts = new List<decimal>();
            TopPartLabels = new List<string>();
            TopPartValues = new List<decimal>();
            AgingSummaries = new List<AgingSummary>();
            BinCodeSummaries = new List<BinCodeSummary>();
            ProjectSummaries = new List<ProjectSummary>();
            AllInventoryItems = new List<InventoryData>();
            FilterDate = DateTime.Today;
        }
    }
    public class AgingSummary
    {
        public string Bracket { get; set; }
        public decimal TotalAmount { get; set; }
        public int TotalQuantity { get; set; }
        public int ItemCount { get; set; }
    }

    public class BinCodeSummary
    {
        public string BinCode { get; set; }
        public decimal TotalAmount { get; set; }
        public int TotalQuantity { get; set; }
    }
    public class ProjectSummary
    {
        public string CustomerCode { get; set; }
        public string? CustomerName { get; set; }
        public decimal TotalAmount { get; set; }
        public int TotalQuantity { get; set; }
        public int ItemCount { get; set; }
    }
}
