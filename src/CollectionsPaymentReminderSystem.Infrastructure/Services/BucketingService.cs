using CollectionsPaymentReminderSystem.Application.Interfaces;
using CollectionsPaymentReminderSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CollectionsPaymentReminderSystem.Infrastructure.Services;

public class BucketingService : IBucketingService
{
    private readonly CollectionsDbContext _context;
    private readonly ILogger<BucketingService> _logger;

    public BucketingService(CollectionsDbContext context, ILogger<BucketingService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<int> UpdateBucketsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var pendingSchedules = await _context.LoanSchedules
            .Where(s => s.Status == "pending" || s.Status == "partial")
            .ToListAsync(cancellationToken);

        var updatedCount = 0;

        foreach (var schedule in pendingSchedules)
        {
            var daysPastDue = (today - schedule.DueDate.Date).Days;
            var oldBucket = schedule.Bucket;
            var newBucket = CalculateBucket(daysPastDue);

            schedule.DaysPastDue = daysPastDue > 0 ? daysPastDue : 0;
            schedule.Bucket = newBucket;
            schedule.UpdatedAt = DateTime.UtcNow;

            // Calculate late fee if overdue
            if (daysPastDue > 0 && schedule.LateFee == 0)
            {
                var lateFeePercentage = 0.05m; // 5% default
                var maxLateFee = 500000m;
                schedule.LateFee = Math.Min(schedule.TotalDue * lateFeePercentage, maxLateFee);
            }

            if (oldBucket != newBucket)
            {
                updatedCount++;
                _logger.LogInformation(
                    "Schedule {ScheduleId} bucket updated from {OldBucket} to {NewBucket} ({DaysPastDue} days)",
                    schedule.ScheduleId, oldBucket, newBucket, daysPastDue);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Updated buckets for {Count} schedules", updatedCount);

        return updatedCount;
    }

    public async Task<Dictionary<int, int>> GetBucketStatisticsAsync(CancellationToken cancellationToken = default)
    {
        var stats = await _context.LoanSchedules
            .Where(s => s.Status == "pending" || s.Status == "partial")
            .GroupBy(s => s.Bucket)
            .Select(g => new { Bucket = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return stats.ToDictionary(s => s.Bucket, s => s.Count);
    }

    private int CalculateBucket(int daysPastDue)
    {
        if (daysPastDue <= 0) return 0;         // Current
        if (daysPastDue <= 30) return 1;        // 1-30 days
        if (daysPastDue <= 60) return 2;        // 31-60 days
        if (daysPastDue <= 90) return 3;        // 61-90 days
        return 4;                                // 90+ days
    }
}
