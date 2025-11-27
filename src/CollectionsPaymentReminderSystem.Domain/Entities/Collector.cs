namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class Collector
{
    public long CollectorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? EmployeeId { get; set; }
    public string? Region { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual ICollection<CollectorAssignment> CollectorAssignments { get; set; } = new List<CollectorAssignment>();
}
