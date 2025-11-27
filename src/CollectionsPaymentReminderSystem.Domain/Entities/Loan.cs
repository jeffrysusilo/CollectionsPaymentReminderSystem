namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class Loan
{
    public long LoanId { get; set; }
    public long CustomerId { get; set; }
    public string LoanNumber { get; set; } = string.Empty;
    public string? ProductCode { get; set; }
    public decimal PrincipalAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int TenorMonths { get; set; }
    public decimal InterestRate { get; set; }
    public string Status { get; set; } = "active"; // active, paid_off, written_off, restructured
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual Customer Customer { get; set; } = null!;
    public virtual ICollection<LoanSchedule> LoanSchedules { get; set; } = new List<LoanSchedule>();
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public virtual ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();
}
