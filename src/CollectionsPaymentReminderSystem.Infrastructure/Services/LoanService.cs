using CollectionsPaymentReminderSystem.Application.Interfaces;
using CollectionsPaymentReminderSystem.Domain.Entities;
using CollectionsPaymentReminderSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CollectionsPaymentReminderSystem.Infrastructure.Services;

public class LoanService : ILoanService
{
    private readonly CollectionsDbContext _context;
    private readonly ILogger<LoanService> _logger;

    public LoanService(CollectionsDbContext context, ILogger<LoanService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Loan> CreateLoanAsync(Loan loan, CancellationToken cancellationToken = default)
    {
        _context.Loans.Add(loan);
        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Loan created: {LoanId} for Customer: {CustomerId}", loan.LoanId, loan.CustomerId);
        return loan;
    }

    public async Task<bool> GenerateScheduleAsync(long loanId, CancellationToken cancellationToken = default)
    {
        var loan = await _context.Loans.FindAsync(new object[] { loanId }, cancellationToken);
        if (loan == null)
        {
            _logger.LogWarning("Loan not found: {LoanId}", loanId);
            return false;
        }

        // Check if schedule already exists
        var existingSchedules = await _context.LoanSchedules
            .Where(s => s.LoanId == loanId)
            .AnyAsync(cancellationToken);

        if (existingSchedules)
        {
            _logger.LogWarning("Schedule already exists for Loan: {LoanId}", loanId);
            return false;
        }

        // Calculate monthly payment (simple annuity formula)
        var monthlyRate = loan.InterestRate / 100 / 12;
        var n = loan.TenorMonths;
        decimal monthlyPayment;

        if (monthlyRate > 0)
        {
            var numerator = loan.PrincipalAmount * (decimal)monthlyRate;
            var denominator = (decimal)(1 - Math.Pow((double)(1 + monthlyRate), -n));
            monthlyPayment = numerator / denominator;
        }
        else
        {
            monthlyPayment = loan.PrincipalAmount / n;
        }

        var schedules = new List<LoanSchedule>();
        var outstandingBalance = loan.PrincipalAmount;

        for (int i = 1; i <= loan.TenorMonths; i++)
        {
            var interestDue = outstandingBalance * (decimal)monthlyRate;
            var principalDue = monthlyPayment - interestDue;

            // Last installment adjustment
            if (i == loan.TenorMonths)
            {
                principalDue = outstandingBalance;
            }

            schedules.Add(new LoanSchedule
            {
                LoanId = loanId,
                InstallmentNo = i,
                DueDate = loan.StartDate.AddMonths(i),
                PrincipalDue = Math.Round(principalDue, 2),
                InterestDue = Math.Round(interestDue, 2),
                Status = "pending",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });

            outstandingBalance -= principalDue;
        }

        _context.LoanSchedules.AddRange(schedules);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Generated {Count} schedules for Loan: {LoanId}", schedules.Count, loanId);
        return true;
    }

    public async Task<Loan?> GetLoanByIdAsync(long loanId, CancellationToken cancellationToken = default)
    {
        return await _context.Loans
            .Include(l => l.Customer)
            .Include(l => l.LoanSchedules)
            .FirstOrDefaultAsync(l => l.LoanId == loanId, cancellationToken);
    }

    public async Task<List<Loan>> GetActiveLoansAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Loans
            .Where(l => l.Status == "active")
            .Include(l => l.Customer)
            .ToListAsync(cancellationToken);
    }
}
