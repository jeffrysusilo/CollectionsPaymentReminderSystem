namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class CollectorAssignment
{
    public long AssignmentId { get; set; }
    public long ScheduleId { get; set; }
    public long CollectorId { get; set; }
    public DateTime AssignedAt { get; set; }
    public string Status { get; set; } = "open"; // open, closed, escalated
    public string? Notes { get; set; }
    public DateTime? LastContactDate { get; set; }
    public DateTime? NextFollowUpDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual LoanSchedule LoanSchedule { get; set; } = null!;
    public virtual Collector Collector { get; set; } = null!;
}
