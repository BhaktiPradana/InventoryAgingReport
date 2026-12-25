using InventoryDashboard.Models;

namespace InventoryDashboard.Models.ViewModels
{
    public class HistoryGroupViewModel
    {
        public string MonthYear { get; set; }
        public List<UploadHistory> Uploads { get; set; }
    }
}
