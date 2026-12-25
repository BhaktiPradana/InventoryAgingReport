using System.ComponentModel.DataAnnotations;

namespace InventoryDashboard.Models
{
    public class UploadHistory
    {
        public int Id { get; set; }

        [StringLength(255)]
        public string FileName { get; set; }

        [StringLength(100)]
        public string UploadedBy { get; set; }

        public DateTime UploadTimestamp { get; set; }

        public int ItemCount { get; set; }
    }
}
