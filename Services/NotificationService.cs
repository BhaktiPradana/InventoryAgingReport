using DocumentFormat.OpenXml.Wordprocessing;
using InventoryDashboard.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using System.IO;

namespace InventoryDashboard.Services
{
    public class NotificationService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<NotificationService> _logger;
        private readonly string _baseUrl;
        private readonly string _fromAddress;
        private static DateTime _lastReminderSentDate = DateTime.MinValue;
        private static DateTime _lastNotificationSentDate = DateTime.MinValue;

        private const int ReminderHour = 16;
        private const int NotificationHour = 17;
        private const int ReminderMinute = 0;
        private const int NotificationMinute = 00;

        public NotificationService(IServiceScopeFactory scopeFactory, ILogger<NotificationService> logger, IConfiguration config)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _baseUrl = config.GetValue<string>("ApplicationSettings:BaseUrl") ?? "http://localhost/Inventory";
            _fromAddress = config.GetValue<string>("SmtpSettings:FromAddress") ?? "noreply@example.com";
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Notification Service is starting.");

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                if (stoppingToken.IsCancellationRequested) break;

                TimeZoneInfo timeZone;
                try
                {

                    timeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                }
                catch (TimeZoneNotFoundException)
                {
                    try
                    {

                        timeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Jakarta");
                    }
                    catch (TimeZoneNotFoundException ex)
                    {
                        _logger.LogCritical(ex, "Critical: Neither 'SE Asia Standard Time' nor 'Asia/Jakarta' time zone was found. Cannot proceed with scheduled tasks.");
                        continue;
                    }
                }

                var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);
                _logger.LogDebug($"Current time (WIB/GMT+7) is: {now:HH:mm:ss}.");
                if (now.DayOfWeek == DayOfWeek.Sunday)
                {
                    _logger.LogInformation("It is Sunday, skipping all email notification tasks.");
                    continue;
                }

                try
                {

                    if (now.Hour == ReminderHour &&
                        now.Minute >= ReminderMinute && now.Minute < ReminderMinute + 7 &&
                        _lastReminderSentDate.Date != now.Date)
                    {
                        if (await HasInventoryBeenUploadedToday(now.Date) == false)
                        {
                            _logger.LogInformation($"Running {ReminderHour}:{ReminderMinute} PM update reminder task (4:37 PM WIB).");
                            await SendUpdateReminderAsync();
                            _lastReminderSentDate = now.Date;
                        }
                    }

                    if (now.Hour == NotificationHour &&
                        now.Minute >= NotificationMinute && now.Minute < NotificationMinute + 10 &&
                        _lastNotificationSentDate.Date != now.Date)
                    {
                        _logger.LogInformation($"Running {NotificationHour}:{NotificationMinute} PM update notification task (5:00 PM WIB).");
                        await SendUpdateNotificationAsync(now.Date);
                        _lastNotificationSentDate = now.Date;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred in NotificationService loop.");
                }
            }
        }

        private async Task<bool> HasInventoryBeenUploadedToday(DateTime date)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var hasUpload = await dbContext.UploadHistory
                .AnyAsync(h => h.UploadTimestamp.Date == date.Date);

            return hasUpload;
        }

        private async Task SendUpdateReminderAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

            var userEmails = await dbContext.Users
                .Where(u => !string.IsNullOrEmpty(u.Email))
                .Select(u => u.Email!)
                .ToListAsync();

            userEmails = userEmails.Where(e => e.Contains("@")).ToList();

            var to = userEmails.ToArray();

            if (!to.Any())
            {
                _logger.LogWarning("No users found to send reminder.");
                return;
            }

            var subject = "★ [REMINDER] Dashboard PCBA (FG) Aging Report Update Required ★";
            var body = $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 20px auto; border: 1px solid #ddd; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 12px rgba(0,0,0,0.1);'>
                    <div style='background-color: #007bff; color: white; padding: 20px 25px; text-align: center;'>
                        <h2 style='margin: 0;'>🔔 Alert: Daily Dashboard PCBA (FG) Aging Report Update</h2>
                    </div>
                    <div style='padding: 25px; text-align: center; color: #333;'>
                        <p style='font-size: 1.1em;'>Dear Team,</p>
                        <p>This is an important reminder to immediately <strong>upload the latest Inventory Report</strong> to the dashboard before 5:00 PM WIB today.</p>
                        <p style='margin-top: 30px;'><strong>Status:</strong> <span style='color: #dc3545; font-weight: bold;'>Not Yet Updated</span></p>

                        <a href='{_baseUrl}/Account/Login' style='display: inline-block; padding: 10px 25px; margin-top: 20px; background-color: #28a745; color: white; text-decoration: none; border-radius: 8px; font-weight: bold; box-shadow: 0 4px 8px rgba(40,167,69,0.4);'>
                            LOGIN TO UPLOAD
                        </a>

                        <p style='font-size: 0.9em; color: #6c757d; margin-top: 25px;'>Thank you for your cooperation.<br/>Inventory System Automation</p>
                    </div>
                    <div style='background-color: #f8f9fa; padding: 15px; text-align: center; font-size: 0.8em; color: #6c757d;'>
                        Dashboard URL: <a href='{_baseUrl}' style='color: #007bff;'>{_baseUrl}</a>
                    </div>
                </div>";

            await emailService.SendEmailAsync(
                to,
                subject,
                body);

            _logger.LogInformation($"Reminder sent to {to.Length} users.");
        }

        private async Task SendUpdateNotificationAsync(DateTime date)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
            var ftpService = scope.ServiceProvider.GetRequiredService<IFtpService>();
            var snapshotService = scope.ServiceProvider.GetRequiredService<ISnapshotService>();

            var uploadsToday = await dbContext.UploadHistory
                .Where(h => h.UploadTimestamp.Date == date)
                .OrderByDescending(h => h.UploadTimestamp)
                .ToListAsync();

            string subject;
            string bodyHtml;
            var attachments = new List<(string Path, string RemoteFileName)>();
            var cleanupPaths = new List<string>();
            string snapshotFileName = null;
            string snapshotDownloadPath = null;
            string excelDownloadPath = null;
            string snapshotTag = "";

            try
            {
                if (uploadsToday.Any())
                {
                    var lastUpload = uploadsToday.First();
                    subject = $"★ [INFO] Dashboard PCBA (FG) Aging Report - {date:dd MMM yyyy} ★";
                    string localSnapshotPath = await snapshotService.CaptureAndSaveDashboardSnapshotAsync(date);

                    if (System.IO.File.Exists(localSnapshotPath))
                    {

                        snapshotFileName = $"snapshot_{date:yyyyMMdd}_{Path.GetFileNameWithoutExtension(localSnapshotPath).Split('_').Last()}.png";
                        await ftpService.UploadLocalFileAsync(localSnapshotPath, snapshotFileName);

                        snapshotDownloadPath = Path.Combine(Path.GetTempPath(), snapshotFileName);
                        await ftpService.DownloadFileAsync(snapshotFileName, snapshotDownloadPath);
                        attachments.Add((snapshotDownloadPath, snapshotFileName));

                        cleanupPaths.Add(localSnapshotPath);
                        cleanupPaths.Add(snapshotDownloadPath);

                        string cidUrl = $"cid:{snapshotFileName}";

                        snapshotTag = $@"
                            <div style='text-align: center; margin: 30px auto 20px; width: 1400px;'>
                                <img src='{cidUrl}'
                                    alt='Dashboard Snapshot for {date:dd MMM yyyy}'
                                    style='width: 100%; height: auto; display: block; margin: 0 auto; border: 1px solid #ddd; box-shadow: 0 4px 8px rgba(0,0,0,0.1); border-radius: 4px;'
                                    onerror=""this.onerror=null;this.src='{_baseUrl}/Images/NoSnapshotAvailable.png'; this.alt='Snapshot Not Found';""
                                />
                            </div>";
                    }

                    string excelRemoteFileName = lastUpload.FileName;
                    excelDownloadPath = Path.Combine(Path.GetTempPath(), excelRemoteFileName);

                    try
                    {

                        await ftpService.DownloadFileAsync(excelRemoteFileName, excelDownloadPath);
                        attachments.Add((excelDownloadPath, excelRemoteFileName));

                        cleanupPaths.Add(excelDownloadPath);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to download Excel file {excelRemoteFileName} from FTP for attachment.");
                    }

                    bodyHtml = $@"
                        <div style='font-family: Arial, sans-serif;'>
                            <div style='max-width: 700px; margin: 0 auto; color: #333;'>
                                <div style='background-color: #e9f7ef; color: #1e7e34; padding: 20px 25px; text-align: center; border-bottom: 4px solid #1e7e34;'>
                                    <h2 style='margin: 0;'>✅ PCBA (FG) Aging Report Successfully Updated!</h2>
                                </div>
                                <div style='padding: 25px 25px 5px; text-align: center;'>
                                    <p style='font-size: 1.1em; margin-bottom: 10px;'>The Inventory Dashboard has been successfully updated today, <strong>{date:dd MMM yyyy}</strong>.</p>
                                    <p style='font-size: 0.9em; color: #6c757d; margin-top: 5px; font-weight: bold;'>
                                        *The Excel file and image snapshots are attached to this email.
                                    </p>
                                </div>
                                <div style='text-align: center; padding: 15px 0 25px;'>
                                    <a href='{_baseUrl}' style='display: inline-block; padding: 10px 25px; background-color: #007bff; color: white; text-decoration: none; border-radius: 8px; font-weight: bold; box-shadow: 0 4px 8px rgba(0,0,0,0.2);'>
                                        VIEW FULL DASHBOARD
                                    </a>
                                </div>
                            </div>
                            {snapshotTag}
                            <div style='max-width: 700px; margin: 0 auto; background-color: #f8f9fa; padding: 15px; text-align: center; font-size: 0.8em; color: #6c757d; border-top: 1px solid #eee;'>
                                Automatic Inventory System Report
                            </div>
                        </div>";
                }
                else
                {

                    subject = $"[ALERT] PCBA (FG) Aging Report NOT Updated - {date:dd MMM yyyy}";
                    bodyHtml = $@"
                        <div style='font-family: Arial, sans-serif; max-width: 700px; margin: 0 auto; color: #333;'>
                            <div style='background-color: #f8d7da; color: #721c24; padding: 20px 25px; text-align: center; border-bottom: 4px solid #dc3545;'>
                                <h2 style='margin: 0;'>⚠️ Warning: Data Not Yet Updated!</h2>
                            </div>
                            <div style='padding: 25px; text-align: center;'>
                                <p><strong style='color:#dc3545;'>Attention:</strong> No inventory file was uploaded to the dashboard today ({date:dd MMM yyyy}).</p>
                                <p>The dashboard currently displays outdated data. Please check with the relevant team or upload immediately.</p>
                                <p style='margin-top: 20px;'>Dashboard URL: <a href='{_baseUrl}' style='color: #007bff;'>{_baseUrl}</a></p>
                            </div>
                        </div>";
                }

                var to = new[] { "manager@example.com" };
                var bcc = Array.Empty<string>();

                await emailService.SendEmailAsync(to, subject, bodyHtml, bcc: bcc, attachments: attachments, contentIdForSnapshot: snapshotFileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CRITICAL ERROR during SendUpdateNotificationAsync process.");
            }
            finally
            {

                foreach (var path in cleanupPaths)
                {
                    if (System.IO.File.Exists(path))
                    {
                        try { System.IO.File.Delete(path); }
                        catch (Exception ex) { _logger.LogError(ex, $"Failed to clean up temporary file: {path}"); }
                    }
                }
            }
            _logger.LogInformation($"Daily status notification sent (Updated: {uploadsToday.Any()}).");
        }
    }
}
