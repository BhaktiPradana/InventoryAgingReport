using System.ComponentModel.DataAnnotations;

namespace InventoryDashboard.Models.ViewModels
{
    public class RegisterViewModel
    {
        [Required]
        public string EmployeeBadgeNumber { get; set; }
        [Required]
        public string FullName { get; set; }
        [Required]
        [EmailAddress]
        public string Email { get; set; }
        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }
        [Compare("Password")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }
    }
}
