using Microsoft.EntityFrameworkCore;
using InventoryDashboard.Models;

namespace InventoryDashboard.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<User> Users { get; set; }
        public DbSet<InventoryData> InventoryData { get; set; }
        public DbSet<UploadHistory> UploadHistory { get; set; }
        public DbSet<Customer> CustomerMaster { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.EmployeeBadgeNumber)
                .IsUnique();
            modelBuilder.Entity<Customer>().HasKey(c => c.CustomerCode);
            modelBuilder.Entity<Customer>().ToTable("CustomerMaster");
        }
    }
}
