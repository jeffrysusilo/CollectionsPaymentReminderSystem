namespace CollectionsPaymentReminderSystem.Application.Interfaces;

public interface INotificationProvider
{
    string Channel { get; }
    Task<(bool Success, string? MessageId, string? Error)> SendMessageAsync(
        string recipient,
        string message,
        string? subject = null,
        CancellationToken cancellationToken = default);
}
