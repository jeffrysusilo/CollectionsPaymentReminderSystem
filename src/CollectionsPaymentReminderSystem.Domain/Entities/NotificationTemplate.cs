namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class NotificationTemplate
{
    public long TemplateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty; // whatsapp, sms, email
    public string EventType { get; set; } = string.Empty; // h_minus_3, h_day, h_plus_3, etc.
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public string? Variables { get; set; } // JSON: ["name", "amount", "due_date"]
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();
}
