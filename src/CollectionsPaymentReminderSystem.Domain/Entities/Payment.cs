namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class Payment
{
    public long PaymentId { get; set; }
    public long LoanId { get; set; }
    public long? ScheduleId { get; set; }
    public decimal Amount { get; set; }
    public string? Method { get; set; } // bank_transfer, cash, va, ewallet
    public string? ReferenceNo { get; set; }
    public DateTime PaymentDate { get; set; }
    public string Status { get; set; } = "pending"; // pending, success, failed, reversed
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual Loan Loan { get; set; } = null!;
    public virtual LoanSchedule? LoanSchedule { get; set; }
}
