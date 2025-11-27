using Hangfire;
using CollectionsPaymentReminderSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CollectionsPaymentReminderSystem.Infrastructure.Jobs;

public class SendReminderJob
{
    private readonly CollectionsDbContext _context;
    private readonly ILogger<SendReminderJob> _logger;

    public SendReminderJob(CollectionsDbContext context, ILogger<SendReminderJob> logger)
    {
        _context = context;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 2)]
    public async Task ExecuteAsync(string eventType)
    {
        _logger.LogInformation("Starting Send Reminder Job for event: {EventType}", eventType);
        var startTime = DateTime.UtcNow;

        try
        {
            var today = DateTime.UtcNow.Date;
            DateTime? targetDate = eventType switch
            {
                "h_minus_3" => today.AddDays(3),
                "h_day" => today,
                "h_plus_3" => today.AddDays(-3),
                "h_plus_7" => today.AddDays(-7),
                _ => null
            };

            if (!targetDate.HasValue)
            {
                _logger.LogWarning("Invalid event type: {EventType}", eventType);
                return;
            }

            var schedules = await _context.LoanSchedules
                .Include(s => s.Loan)
                    .ThenInclude(l => l.Customer)
                .Where(s => s.DueDate.Date == targetDate.Value && 
                           (s.Status == "pending" || s.Status == "partial"))
                .ToListAsync();

            _logger.LogInformation("Found {Count} schedules for reminders", schedules.Count);

            foreach (var schedule in schedules)
            {
                var customer = schedule.Loan.Customer;
                var phone = customer.Phone;

                if (string.IsNullOrEmpty(phone))
                {
                    _logger.LogWarning("No phone for customer {CustomerId}", customer.CustomerId);
                    continue;
                }

                // TODO: Integrate with NotificationService
                _logger.LogInformation(
                    "Would send reminder to {Phone} for Schedule {ScheduleId}", 
                    phone, schedule.ScheduleId);
            }

            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            _logger.LogInformation("Send Reminder Job completed in {Duration}ms", duration);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Send Reminder Job failed");
            throw;
        }
    }
}
