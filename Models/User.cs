using System.ComponentModel.DataAnnotations;

namespace InventoryDashboard.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string EmployeeBadgeNumber { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; }
        [StringLength(256)]
        [EmailAddress]
        public string? Email { get; set; }

        [Required]
        public string PasswordHash { get; set; }

        [Required]
        public string PasswordSalt { get; set; }
    }
}
