using CollectionsPaymentReminderSystem.Domain.Entities;

namespace CollectionsPaymentReminderSystem.Application.Interfaces;

public interface ILoanService
{
    Task<Loan> CreateLoanAsync(Loan loan, CancellationToken cancellationToken = default);
    Task<bool> GenerateScheduleAsync(long loanId, CancellationToken cancellationToken = default);
    Task<Loan?> GetLoanByIdAsync(long loanId, CancellationToken cancellationToken = default);
    Task<List<Loan>> GetActiveLoansAsync(CancellationToken cancellationToken = default);
}

