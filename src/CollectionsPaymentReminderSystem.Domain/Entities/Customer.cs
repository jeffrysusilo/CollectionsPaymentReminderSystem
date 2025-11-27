namespace CollectionsPaymentReminderSystem.Domain.Entities;

public class Customer
{
    public long CustomerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Nik { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool BlacklistedFlag { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();
}
