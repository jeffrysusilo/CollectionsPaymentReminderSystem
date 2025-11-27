namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class NotificationLog
{
    public long LogId { get; set; }
    public long? ScheduleId { get; set; }
    public long LoanId { get; set; }
    public long? TemplateId { get; set; }
    public string Channel { get; set; } = string.Empty; // whatsapp, sms, email
    public string Recipient { get; set; } = string.Empty;
    public string? Subject { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "pending"; // pending, sent, failed, delivered
    public string? ExternalId { get; set; } // Twilio/WhatsApp message ID
    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual LoanSchedule? LoanSchedule { get; set; }
    public virtual Loan Loan { get; set; } = null!;
    public virtual NotificationTemplate? NotificationTemplate { get; set; }
}
