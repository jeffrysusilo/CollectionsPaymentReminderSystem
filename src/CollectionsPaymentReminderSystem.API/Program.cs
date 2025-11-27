using CollectionsPaymentReminderSystem.Application.Interfaces;
using CollectionsPaymentReminderSystem.Infrastructure.Data;
using CollectionsPaymentReminderSystem.Infrastructure.Jobs;
using CollectionsPaymentReminderSystem.Infrastructure.Notifications;
using CollectionsPaymentReminderSystem.Infrastructure.Services;
using Hangfire;
using Hangfire.Dashboard;
using Hangfire.SqlServer;
using Microsoft.EntityFrameworkCore;
using Serilog;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/app-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Add Serilog
    builder.Host.UseSerilog();

    // Add Controllers
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() { Title = "Collections & Payment Reminder API", Version = "v1" });
    });

    // Configure Database
    builder.Services.AddDbContext<CollectionsDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

    // Configure Hangfire
    builder.Services.AddHangfire(configuration => configuration
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UseSqlServerStorage(builder.Configuration.GetConnectionString("HangfireConnection") ?? 
            builder.Configuration.GetConnectionString("DefaultConnection"),
            new SqlServerStorageOptions
            {
                CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                QueuePollInterval = TimeSpan.Zero,
                UseRecommendedIsolationLevel = true,
                DisableGlobalLocks = true
            }));

    builder.Services.AddHangfireServer();

    // Register Services
    builder.Services.AddScoped<ILoanService, LoanService>();
    builder.Services.AddScoped<IBucketingService, BucketingService>();
    
    // Register Notification Providers
    builder.Services.AddSingleton<INotificationProvider, TwilioSmsProvider>();
    builder.Services.AddSingleton<INotificationProvider, TwilioWhatsAppProvider>();
    builder.Services.AddSingleton<INotificationProvider, SmtpEmailProvider>();

    // Register Jobs
    builder.Services.AddScoped<NightlyDueCalculationJob>();
    builder.Services.AddScoped<SendReminderJob>();

    // Add Health Checks
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<CollectionsDbContext>();

    // Add CORS if needed
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll",
            policy => policy.AllowAnyOrigin()
                           .AllowAnyMethod()
                           .AllowAnyHeader());
    });

    var app = builder.Build();

    // Configure the HTTP request pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseSerilogRequestLogging();

    // app.UseHttpsRedirection(); // Uncomment for HTTPS

    app.UseCors("AllowAll");

    app.UseAuthorization();

    app.MapControllers();

    // Health Check endpoints
    app.MapHealthChecks("/health");

    // Configure Hangfire Dashboard
    app.UseHangfireDashboard("/hangfire", new DashboardOptions
    {
        Authorization = new[] { new HangfireAuthorizationFilter() }
    });

    // Schedule recurring jobs
    RecurringJob.AddOrUpdate<NightlyDueCalculationJob>(
        "nightly-due-calculation",
        job => job.ExecuteAsync(),
        Cron.Daily(0, 0)); // Run at midnight UTC

    RecurringJob.AddOrUpdate<SendReminderJob>(
        "send-reminder-h-minus-3",
        job => job.ExecuteAsync("h_minus_3"),
        Cron.Daily(9, 0)); // Run at 9 AM UTC

    RecurringJob.AddOrUpdate<SendReminderJob>(
        "send-reminder-h-day",
        job => job.ExecuteAsync("h_day"),
        Cron.Daily(9, 30)); // Run at 9:30 AM UTC

    RecurringJob.AddOrUpdate<SendReminderJob>(
        "send-reminder-h-plus-3",
        job => job.ExecuteAsync("h_plus_3"),
        Cron.Daily(10, 0)); // Run at 10 AM UTC

    Log.Information("Collections & Payment Reminder System starting...");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application start-up failed");
}
finally
{
    Log.CloseAndFlush();
}

// Hangfire Authorization Filter (Allow all for dev - implement proper auth for production)
public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        // TODO: Implement proper authorization
        return true; // Allow all for now
    }
}
