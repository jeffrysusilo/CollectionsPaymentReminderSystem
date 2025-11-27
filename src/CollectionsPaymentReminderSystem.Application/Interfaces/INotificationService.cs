namespace CollectionsPaymentReminderSystem.Application.Interfaces;

public interface INotificationService
{
    Task<bool> SendReminderAsync(long scheduleId, string eventType, CancellationToken cancellationToken = default);
    Task<int> SendBulkRemindersAsync(List<long> scheduleIds, string eventType, CancellationToken cancellationToken = default);
}
