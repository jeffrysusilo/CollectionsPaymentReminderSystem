using CollectionsPaymentReminderSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CollectionsPaymentReminderSystem.Infrastructure.Data;

public class CollectionsDbContext : DbContext
{
    public CollectionsDbContext(DbContextOptions<CollectionsDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers { get; set; } = null!;
    public DbSet<Loan> Loans { get; set; } = null!;
    public DbSet<LoanSchedule> LoanSchedules { get; set; } = null!;
    public DbSet<Payment> Payments { get; set; } = null!;
    public DbSet<Collector> Collectors { get; set; } = null!;
    public DbSet<CollectorAssignment> CollectorAssignments { get; set; } = null!;
    public DbSet<NotificationTemplate> NotificationTemplates { get; set; } = null!;
    public DbSet<NotificationLog> NotificationLogs { get; set; } = null!;
    public DbSet<JobAuditLog> JobAuditLogs { get; set; } = null!;
    public DbSet<SystemConfiguration> SystemConfigurations { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Customer
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("customers");
            entity.HasKey(e => e.CustomerId);
            entity.Property(e => e.CustomerId).HasColumnName("customer_id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.Nik).HasColumnName("nik").HasMaxLength(30);
            entity.Property(e => e.Phone).HasColumnName("phone").HasMaxLength(30);
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(100);
            entity.Property(e => e.Address).HasColumnName("address").HasMaxLength(500);
            entity.Property(e => e.BlacklistedFlag).HasColumnName("blacklisted_flag").HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(e => e.Nik).IsUnique();
            entity.HasIndex(e => e.Phone);
            entity.HasIndex(e => e.Email);
        });

        // Configure Loan
        modelBuilder.Entity<Loan>(entity =>
        {
            entity.ToTable("loans");
            entity.HasKey(e => e.LoanId);
            entity.Property(e => e.LoanId).HasColumnName("loan_id");
            entity.Property(e => e.CustomerId).HasColumnName("customer_id");
            entity.Property(e => e.LoanNumber).HasColumnName("loan_number").HasMaxLength(50).IsRequired();
            entity.Property(e => e.ProductCode).HasColumnName("product_code").HasMaxLength(50);
            entity.Property(e => e.PrincipalAmount).HasColumnName("principal_amount").HasColumnType("decimal(18,2)");
            entity.Property(e => e.OutstandingAmount).HasColumnName("outstanding_amount").HasColumnType("decimal(18,2)");
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.EndDate).HasColumnName("end_date");
            entity.Property(e => e.TenorMonths).HasColumnName("tenor_months");
            entity.Property(e => e.InterestRate).HasColumnName("interest_rate").HasColumnType("decimal(5,2)");
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue("active");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(e => e.LoanNumber).IsUnique();
            entity.HasIndex(e => e.CustomerId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.StartDate);

            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Loans)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure LoanSchedule
        modelBuilder.Entity<LoanSchedule>(entity =>
        {
            entity.ToTable("loan_schedules");
            entity.HasKey(e => e.ScheduleId);
            entity.Property(e => e.ScheduleId).HasColumnName("schedule_id");
            entity.Property(e => e.LoanId).HasColumnName("loan_id");
            entity.Property(e => e.InstallmentNo).HasColumnName("installment_no");
            entity.Property(e => e.DueDate).HasColumnName("due_date");
            entity.Property(e => e.PrincipalDue).HasColumnName("principal_due").HasColumnType("decimal(18,2)");
            entity.Property(e => e.InterestDue).HasColumnName("interest_due").HasColumnType("decimal(18,2)");
            entity.Ignore(e => e.TotalDue); // Computed column
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue("pending");
            entity.Property(e => e.PaidAmount).HasColumnName("paid_amount").HasColumnType("decimal(18,2)").HasDefaultValue(0);
            entity.Property(e => e.PaidAt).HasColumnName("paid_at");
            entity.Property(e => e.Bucket).HasColumnName("bucket").HasDefaultValue(0);
            entity.Property(e => e.DaysPastDue).HasColumnName("days_past_due").HasDefaultValue(0);
            entity.Property(e => e.LateFee).HasColumnName("late_fee").HasColumnType("decimal(18,2)").HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(e => new { e.LoanId, e.InstallmentNo }).IsUnique();
            entity.HasIndex(e => e.DueDate);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Bucket);

            entity.HasOne(e => e.Loan)
                .WithMany(l => l.LoanSchedules)
                .HasForeignKey(e => e.LoanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure Payment
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("payments");
            entity.HasKey(e => e.PaymentId);
            entity.Property(e => e.PaymentId).HasColumnName("payment_id");
            entity.Property(e => e.LoanId).HasColumnName("loan_id");
            entity.Property(e => e.ScheduleId).HasColumnName("schedule_id");
            entity.Property(e => e.Amount).HasColumnName("amount").HasColumnType("decimal(18,2)");
            entity.Property(e => e.Method).HasColumnName("method").HasMaxLength(50);
            entity.Property(e => e.ReferenceNo).HasColumnName("reference_no").HasMaxLength(100);
            entity.Property(e => e.PaymentDate).HasColumnName("payment_date");
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue("pending");
            entity.Property(e => e.Notes).HasColumnName("notes").HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(e => e.LoanId);
            entity.HasIndex(e => e.ReferenceNo);
            entity.HasIndex(e => e.PaymentDate);
            entity.HasIndex(e => e.Status);

            entity.HasOne(e => e.Loan)
                .WithMany(l => l.Payments)
                .HasForeignKey(e => e.LoanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.LoanSchedule)
                .WithMany(s => s.Payments)
                .HasForeignKey(e => e.ScheduleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure Collector
        modelBuilder.Entity<Collector>(entity =>
        {
            entity.ToTable("collectors");
            entity.HasKey(e => e.CollectorId);
            entity.Property(e => e.CollectorId).HasColumnName("collector_id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.EmployeeId).HasColumnName("employee_id").HasMaxLength(50);
            entity.Property(e => e.Region).HasColumnName("region").HasMaxLength(100);
            entity.Property(e => e.Phone).HasColumnName("phone").HasMaxLength(30);
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(100);
            entity.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(e => e.Region);
            entity.HasIndex(e => e.IsActive);
        });

        // Configure CollectorAssignment
        modelBuilder.Entity<CollectorAssignment>(entity =>
        {
            entity.ToTable("collector_assignments");
            entity.HasKey(e => e.AssignmentId);
            entity.Property(e => e.AssignmentId).HasColumnName("assignment_id");
            entity.Property(e => e.ScheduleId).HasColumnName("schedule_id");
            entity.Property(e => e.CollectorId).HasColumnName("collector_id");
            entity.Property(e => e.AssignedAt).HasColumnName("assigned_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue("open");
            entity.Property(e => e.Notes).HasColumnName("notes").HasMaxLength(1000);
            entity.Property(e => e.LastContactDate).HasColumnName("last_contact_date");
            entity.Property(e => e.NextFollowUpDate).HasColumnName("next_follow_up_date");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(e => e.CollectorId);
            entity.HasIndex(e => e.Status);

            entity.HasOne(e => e.LoanSchedule)
                .WithMany(s => s.CollectorAssignments)
                .HasForeignKey(e => e.ScheduleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Collector)
                .WithMany(c => c.CollectorAssignments)
                .HasForeignKey(e => e.CollectorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configure NotificationTemplate
        modelBuilder.Entity<NotificationTemplate>(entity =>
        {
            entity.ToTable("notification_templates");
            entity.HasKey(e => e.TemplateId);
            entity.Property(e => e.TemplateId).HasColumnName("template_id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Channel).HasColumnName("channel").HasMaxLength(20).IsRequired();
            entity.Property(e => e.EventType).HasColumnName("event_type").HasMaxLength(50).IsRequired();
            entity.Property(e => e.Subject).HasColumnName("subject").HasMaxLength(200);
            entity.Property(e => e.Body).HasColumnName("body").IsRequired();
            entity.Property(e => e.Variables).HasColumnName("variables").HasMaxLength(500);
            entity.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(e => e.Channel);
            entity.HasIndex(e => e.EventType);
        });

        // Configure NotificationLog
        modelBuilder.Entity<NotificationLog>(entity =>
        {
            entity.ToTable("notification_logs");
            entity.HasKey(e => e.LogId);
            entity.Property(e => e.LogId).HasColumnName("log_id");
            entity.Property(e => e.ScheduleId).HasColumnName("schedule_id");
            entity.Property(e => e.LoanId).HasColumnName("loan_id");
            entity.Property(e => e.TemplateId).HasColumnName("template_id");
            entity.Property(e => e.Channel).HasColumnName("channel").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Recipient).HasColumnName("recipient").HasMaxLength(200).IsRequired();
            entity.Property(e => e.Subject).HasColumnName("subject").HasMaxLength(200);
            entity.Property(e => e.Message).HasColumnName("message").IsRequired();
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue("pending");
            entity.Property(e => e.ExternalId).HasColumnName("external_id").HasMaxLength(200);
            entity.Property(e => e.SentAt).HasColumnName("sent_at");
            entity.Property(e => e.DeliveredAt).HasColumnName("delivered_at");
            entity.Property(e => e.ErrorMessage).HasColumnName("error_message").HasMaxLength(500);
            entity.Property(e => e.RetryCount).HasColumnName("retry_count").HasDefaultValue(0);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(e => e.ScheduleId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.SentAt);

            entity.HasOne(e => e.LoanSchedule)
                .WithMany(s => s.NotificationLogs)
                .HasForeignKey(e => e.ScheduleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Loan)
                .WithMany(l => l.NotificationLogs)
                .HasForeignKey(e => e.LoanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.NotificationTemplate)
                .WithMany(t => t.NotificationLogs)
                .HasForeignKey(e => e.TemplateId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure JobAuditLog
        modelBuilder.Entity<JobAuditLog>(entity =>
        {
            entity.ToTable("job_audit_logs");
            entity.HasKey(e => e.LogId);
            entity.Property(e => e.LogId).HasColumnName("log_id");
            entity.Property(e => e.JobName).HasColumnName("job_name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.JobType).HasColumnName("job_type").HasMaxLength(100);
            entity.Property(e => e.Payload).HasColumnName("payload");
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue("running");
            entity.Property(e => e.RecordsProcessed).HasColumnName("records_processed").HasDefaultValue(0);
            entity.Property(e => e.RunAt).HasColumnName("run_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.CompletedAt).HasColumnName("completed_at");
            entity.Property(e => e.DurationMs).HasColumnName("duration_ms");
            entity.Property(e => e.ErrorMessage).HasColumnName("error_message");

            entity.HasIndex(e => e.JobName);
            entity.HasIndex(e => e.RunAt);
            entity.HasIndex(e => e.Status);
        });

        // Configure SystemConfiguration
        modelBuilder.Entity<SystemConfiguration>(entity =>
        {
            entity.ToTable("system_configurations");
            entity.HasKey(e => e.ConfigId);
            entity.Property(e => e.ConfigId).HasColumnName("config_id");
            entity.Property(e => e.ConfigKey).HasColumnName("config_key").HasMaxLength(100).IsRequired();
            entity.Property(e => e.ConfigValue).HasColumnName("config_value").HasMaxLength(500);
            entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(e => e.ConfigKey).IsUnique();
        });
    }
}
