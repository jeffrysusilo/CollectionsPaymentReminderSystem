namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class JobAuditLog
{
    public long LogId { get; set; }
    public string JobName { get; set; } = string.Empty;
    public string? JobType { get; set; }
    public string? Payload { get; set; }
    public string Status { get; set; } = "running"; // running, success, failed
    public int RecordsProcessed { get; set; }
    public DateTime RunAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public long? DurationMs { get; set; }
    public string? ErrorMessage { get; set; }
}
