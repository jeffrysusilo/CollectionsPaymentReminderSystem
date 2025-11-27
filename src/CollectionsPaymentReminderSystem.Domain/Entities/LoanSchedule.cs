namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class LoanSchedule
{
    public long ScheduleId { get; set; }
    public long LoanId { get; set; }
    public int InstallmentNo { get; set; }
    public DateTime DueDate { get; set; }
    public decimal PrincipalDue { get; set; }
    public decimal InterestDue { get; set; }
    public decimal TotalDue => PrincipalDue + InterestDue;
    public string Status { get; set; } = "pending"; // pending, paid, partial, waived
    public decimal PaidAmount { get; set; }
    public DateTime? PaidAt { get; set; }
    public int Bucket { get; set; } // 0 = current, 1-30, 31-60, 61-90, 90+
    public int DaysPastDue { get; set; }
    public decimal LateFee { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual Loan Loan { get; set; } = null!;
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public virtual ICollection<CollectorAssignment> CollectorAssignments { get; set; } = new List<CollectorAssignment>();
    public virtual ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();
}
