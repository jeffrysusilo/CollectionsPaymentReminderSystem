namespace CollectionsPaymentReminderSystem.Application.Interfaces;

public interface IBucketingService
{
    Task<int> UpdateBucketsAsync(CancellationToken cancellationToken = default);
    Task<Dictionary<int, int>> GetBucketStatisticsAsync(CancellationToken cancellationToken = default);
}
