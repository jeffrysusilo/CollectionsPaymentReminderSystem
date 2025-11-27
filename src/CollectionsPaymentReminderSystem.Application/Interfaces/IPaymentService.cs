using CollectionsPaymentReminderSystem.Domain.Entities;

namespace CollectionsPaymentReminderSystem.Application.Interfaces;

public interface IPaymentService
{
    Task<Payment> RecordPaymentAsync(Payment payment, CancellationToken cancellationToken = default);
    Task<bool> ReconcilePaymentAsync(string referenceNo, CancellationToken cancellationToken = default);
}
