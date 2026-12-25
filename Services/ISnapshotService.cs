namespace InventoryDashboard.Services
{
    public interface ISnapshotService
    {
        Task<string> CaptureAndSaveDashboardSnapshotAsync(DateTime date);
    }
}
