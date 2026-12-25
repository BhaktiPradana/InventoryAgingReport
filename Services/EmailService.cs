using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;
using InventoryDashboard.Models.ViewModels;
using System.IO;

namespace InventoryDashboard.Services
{
    public class EmailService : IEmailService
    {
        private readonly ILogger<EmailService> _logger;
        private readonly string _server;
        private readonly int _port;
        private readonly string _fromAddress;
        private readonly string _fromName;
        private readonly string _username;
        private readonly string _password;
        private readonly bool _enableSsl;
        private readonly string _bccAddress;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _logger = logger;
            var smtpSettings = config.GetSection("SmtpSettings");
            _server = smtpSettings["Server"];
            _port = smtpSettings.GetValue<int>("Port");
            _fromAddress = smtpSettings["FromAddress"];
            _fromName = smtpSettings["FromName"];
            _username = smtpSettings["Username"];
            _password = smtpSettings["Password"];
            _enableSsl = smtpSettings.GetValue<bool>("EnableSsl");
            _bccAddress = smtpSettings["BccAddress"];
        }

        public async Task SendEmailAsync(
            IEnumerable<string> to,
            string subject,
            string body,
            IEnumerable<string>? cc = null,
            IEnumerable<string>? bcc = null,
            List<(string Path, string RemoteFileName)>? attachments = null,
            string? contentIdForSnapshot = null)
        {
            if (to == null || !to.Any())
            {
                _logger.LogWarning("Email not sent. 'To' address list is empty.");
                return;
            }

            var disposableResources = new List<IDisposable>();

            try
            {
                var from = new MailAddress(_fromAddress, _fromName);
                var message = new MailMessage
                {
                    From = from,
                    Subject = subject,
                    IsBodyHtml = true,
                    Body = body
                };
                disposableResources.Add(message);

                var snapshotAttachment = attachments?.FirstOrDefault(a => a.RemoteFileName == contentIdForSnapshot);
                bool isSnapshotAttached = snapshotAttachment.HasValue && contentIdForSnapshot != null;

                if (isSnapshotAttached)
                {
                    var snapshotPath = snapshotAttachment.Value.Path;

                    var alternateView = AlternateView.CreateAlternateViewFromString(body, null, "text/html");
                    disposableResources.Add(alternateView);

                    var snapshotStream = new MemoryStream(await File.ReadAllBytesAsync(snapshotPath));
                    disposableResources.Add(snapshotStream);

                    var resource = new LinkedResource(snapshotStream, "image/png")
                    {
                        ContentId = contentIdForSnapshot
                    };
                    disposableResources.Add(resource);

                    alternateView.LinkedResources.Add(resource);
                    message.AlternateViews.Add(alternateView);

                    _logger.LogInformation($"Snapshot attached as LinkedResource (CID: {contentIdForSnapshot})");

                    attachments.Remove(snapshotAttachment.Value);
                }

                if (attachments != null && attachments.Any())
                {
                    foreach (var attachmentData in attachments)
                    {
                        if (File.Exists(attachmentData.Path))
                        {

                            var memoryStream = new MemoryStream(await File.ReadAllBytesAsync(attachmentData.Path));
                            var attachment = new Attachment(memoryStream, attachmentData.RemoteFileName);

                            disposableResources.Add(memoryStream);
                            disposableResources.Add(attachment);

                            message.Attachments.Add(attachment);
                            _logger.LogInformation($"Attaching file: {attachmentData.RemoteFileName} from temp path.");
                        }
                        else
                        {
                            _logger.LogWarning($"Attachment file not found at path: {attachmentData.Path}");
                        }
                    }
                }

                foreach (var email in to) { message.To.Add(email); }
                if (cc != null) { foreach (var email in cc) { message.CC.Add(email); } }
                if (bcc != null) { foreach (var email in bcc) { message.Bcc.Add(email); } }
                if (!string.IsNullOrEmpty(_bccAddress))
                {
                    message.Bcc.Add(_bccAddress);
                }

                using (var client = new SmtpClient(_server, _port)
                {
                    EnableSsl = _enableSsl,
                    Timeout = 120000
                })
                {
                    if (!string.IsNullOrEmpty(_username))
                    {
                        client.Credentials = new NetworkCredential(_username, _password);
                    }
                    await client.SendMailAsync(message);
                }

                _logger.LogInformation("Email sent successfully to: {To}", string.Join(", ", to));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to: {To}", string.Join(", ", to));
                throw;
            }
            finally
            {
                foreach (var resource in disposableResources)
                {
                    try
                    {
                        resource.Dispose();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to dispose resource.");
                    }
                }
            }
        }
    }
}
