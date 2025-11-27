using Hangfire;
using CollectionsPaymentReminderSystem.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace CollectionsPaymentReminderSystem.Infrastructure.Jobs;

public class NightlyDueCalculationJob
{
    private readonly IBucketingService _bucketingService;
    private readonly ILogger<NightlyDueCalculationJob> _logger;

    public NightlyDueCalculationJob(IBucketingService bucketingService, ILogger<NightlyDueCalculationJob> logger)
    {
        _bucketingService = bucketingService;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync()
    {
        _logger.LogInformation("Starting Nightly Due Calculation Job");
        var startTime = DateTime.UtcNow;

        try
        {
            var updatedCount = await _bucketingService.UpdateBucketsAsync();
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            _logger.LogInformation(
                "Nightly Due Calculation Job completed. Updated: {Count} schedules in {Duration}ms",
                updatedCount, duration);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nightly Due Calculation Job failed");
            throw;
        }
    }
}
