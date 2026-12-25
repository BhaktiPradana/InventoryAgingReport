using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryDashboard.Models
{
    public class InventoryData
    {
        public int Id { get; set; }
        public string? CustomerCode { get; set; }
        public string? ItemNo { get; set; }
        public string? Description { get; set; }
        public string? BinCode { get; set; }
        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Amount { get; set; }

        public int DaysOld { get; set; }
        public string? Remarks { get; set; }
        public DateTime UploadTimestamp { get; set; }
    }
}
