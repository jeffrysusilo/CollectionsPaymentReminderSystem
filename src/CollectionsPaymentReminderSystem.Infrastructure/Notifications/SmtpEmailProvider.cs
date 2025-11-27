using CollectionsPaymentReminderSystem.Application.Interfaces;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;

namespace CollectionsPaymentReminderSystem.Infrastructure.Notifications;

public class SmtpEmailProvider : INotificationProvider
{
    private readonly ILogger<SmtpEmailProvider> _logger;
    private readonly string _smtpHost;
    private readonly int _smtpPort;
    private readonly string _smtpUser;
    private readonly string _smtpPassword;
    private readonly string _fromEmail;

    public string Channel => "email";

    public SmtpEmailProvider(ILogger<SmtpEmailProvider> logger)
    {
        _logger = logger;
        _smtpHost = Environment.GetEnvironmentVariable("SMTP_HOST") ?? "smtp.gmail.com";
        _smtpPort = int.Parse(Environment.GetEnvironmentVariable("SMTP_PORT") ?? "587");
        _smtpUser = Environment.GetEnvironmentVariable("SMTP_USER") ?? "";
        _smtpPassword = Environment.GetEnvironmentVariable("SMTP_PASSWORD") ?? "";
        _fromEmail = Environment.GetEnvironmentVariable("SMTP_FROM_EMAIL") ?? "noreply@company.com";
    }

    public async Task<(bool Success, string? MessageId, string? Error)> SendMessageAsync(
        string recipient,
        string message,
        string? subject = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrEmpty(_smtpUser) || string.IsNullOrEmpty(_smtpPassword))
            {
                _logger.LogWarning("SMTP credentials not configured. Skipping email send.");
                return (false, null, "SMTP not configured");
            }

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(_fromEmail),
                Subject = subject ?? "Notification",
                Body = message,
                IsBodyHtml = message.Contains("<html>", StringComparison.OrdinalIgnoreCase)
            };

            mailMessage.To.Add(recipient);

            using var smtpClient = new SmtpClient(_smtpHost, _smtpPort)
            {
                Credentials = new NetworkCredential(_smtpUser, _smtpPassword),
                EnableSsl = true
            };

            await smtpClient.SendMailAsync(mailMessage, cancellationToken);

            _logger.LogInformation("Email sent successfully to {Recipient}", recipient);

            return (true, Guid.NewGuid().ToString(), null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {Recipient}", recipient);
            return (false, null, ex.Message);
        }
    }
}
