namespace InventoryDashboard.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(
            IEnumerable<string> to,
            string subject,
            string body,
            IEnumerable<string>? cc = null,
            IEnumerable<string>? bcc = null,
            List<(string Path, string RemoteFileName)>? attachments = null,
            string? contentIdForSnapshot = null);
    }
}
