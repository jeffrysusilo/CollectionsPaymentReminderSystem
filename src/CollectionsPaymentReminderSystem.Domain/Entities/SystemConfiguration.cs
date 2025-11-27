namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class SystemConfiguration
{
    public long ConfigId { get; set; }
    public string ConfigKey { get; set; } = string.Empty;
    public string? ConfigValue { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
