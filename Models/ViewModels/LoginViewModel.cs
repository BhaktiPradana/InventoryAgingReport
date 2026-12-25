using System.ComponentModel.DataAnnotations;

namespace InventoryDashboard.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required]
        public string EmployeeBadgeNumber { get; set; }
        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }
    }
}
