# Collections & Payment Reminder System

A comprehensive loan collections and payment reminder system built with .NET 8, designed to automate payment reminders, manage overdue accounts, and provide collection workflow management.

## 🎯 Features

### Core Functionality
- **Automated Payment Schedule Generation**: Generate installment schedules with principal & interest calculations
- **Multi-Channel Reminders**: Send automated reminders via WhatsApp, SMS, and Email
- **Bucketing & Aging**: Automatic classification of overdue accounts (0, 1-30, 31-60, 61-90, 90+ days)
- **Collector Assignment**: Workflow for assigning and tracking collector activities
- **Payment Reconciliation**: Record and reconcile payments from multiple channels
- **Reporting & Dashboard**: Aging reports, collection statistics, and performance metrics

### Technical Highlights
- **Clean Architecture**: Separated Domain, Application, Infrastructure, and API layers
- **Hangfire Scheduler**: Background jobs for reminder sending and bucketing calculations
- **Multi-Provider Notifications**: Adapter pattern for Twilio (SMS/WhatsApp) and SMTP (Email)
- **Entity Framework Core**: Code-first database with SQL Server
- **Redis Caching**: Optional caching for rate-limiting and performance
- **Docker Support**: Containerized deployment with docker-compose
- **Serilog Logging**: Structured logging with file and console sinks

## 📋 Prerequisites

- .NET 8 SDK
- SQL Server 2019+ (or Docker)
- Redis (optional, for caching)
- Twilio Account (for SMS/WhatsApp)
- SMTP Server (for Email)

## 🚀 Quick Start

### 1. Clone Repository
```powershell
git clone <repository-url>
cd CollectionsPaymentReminderSystem
```

### 2. Configure Database
Update connection string in `appsettings.Development.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=CollectionsDB;User Id=sa;Password=YourPassword;TrustServerCertificate=True;"
  }
}
```

### 3. Run Database Scripts
```powershell
# Using SQL Server Management Studio or sqlcmd
sqlcmd -S localhost -U sa -P YourPassword -i database/01_create_schema.sql
sqlcmd -S localhost -U sa -P YourPassword -i database/02_seed_data.sql
```

### 4. Configure Environment Variables
Create `.env` file or set environment variables:
```env
# Twilio Configuration
TWILIO_ACCOUNT_SID=your_account_sid
TWILIO_AUTH_TOKEN=your_auth_token
TWILIO_FROM_NUMBER=+1234567890
TWILIO_WHATSAPP_FROM=whatsapp:+14155238886

# SMTP Configuration
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_USER=your-email@gmail.com
SMTP_PASSWORD=your-app-password
SMTP_FROM_EMAIL=noreply@company.com

# Redis (Optional)
REDIS_CONNECTION=localhost:6379
```

### 5. Run Application
```powershell
cd src/CollectionsPaymentReminderSystem.API
dotnet run
```

Access:
- API: https://localhost:7001
- Swagger UI: https://localhost:7001/swagger
- Hangfire Dashboard: https://localhost:7001/hangfire

## 🐳 Docker Deployment

### Using Docker Compose
```powershell
docker-compose up -d
```

This will start:
- API Application (port 8080)
- SQL Server (port 1433)
- Redis (port 6379)
- Hangfire Dashboard (accessible via API)

### Build Docker Image Only
```powershell
docker build -t collections-payment-reminder .
docker run -p 8080:8080 collections-payment-reminder
```

## 📐 Architecture

```
CollectionsPaymentReminderSystem/
├── src/
│   ├── CollectionsPaymentReminderSystem.API/          # Web API Layer
│   │   ├── Controllers/                                # API Endpoints
│   │   ├── Program.cs                                  # App configuration
│   │   └── appsettings.json                            # Configuration
│   ├── CollectionsPaymentReminderSystem.Application/  # Business Logic
│   │   ├── Interfaces/                                 # Service contracts
│   │   ├── Services/                                   # Service implementations
│   │   └── DTOs/                                       # Data transfer objects
│   ├── CollectionsPaymentReminderSystem.Domain/       # Domain Entities
│   │   └── Entities/                                   # Entity models
│   └── CollectionsPaymentReminderSystem.Infrastructure/ # Infrastructure
│       ├── Data/                                       # DbContext, Repositories
│       ├── Notifications/                              # Notification providers
│       └── Jobs/                                       # Hangfire background jobs
├── database/                                           # SQL Scripts
│   ├── 01_create_schema.sql
│   └── 02_seed_data.sql
└── docker-compose.yml
```

## 🔧 Configuration

### Database Schema
Main tables:
- `customers` - Customer information
- `loans` - Loan records
- `loan_schedules` - Installment schedules
- `payments` - Payment transactions
- `collectors` - Collector profiles
- `collector_assignments` - Assignment tracking
- `notification_templates` - Message templates
- `notification_logs` - Message delivery logs
- `job_audit_logs` - Job execution logs
- `system_configurations` - System settings

### Hangfire Jobs

#### NightlyDueCalculationJob
- **Schedule**: Daily at 00:00 UTC
- **Purpose**: Update `days_past_due` and `bucket` for all pending schedules

#### SendReminderJob
- **Schedule**: Configurable (H-3, H-Day, H+3, H+7)
- **Purpose**: Send automated payment reminders

#### RetryFailedNotificationsJob
- **Schedule**: Every 30 minutes
- **Purpose**: Retry failed notifications with backoff

#### EscalationJob
- **Schedule**: Daily
- **Purpose**: Escalate accounts > 90 days overdue

## 📡 API Endpoints

### Loans
```
POST   /api/loans                    # Create new loan
GET    /api/loans/{id}               # Get loan details
POST   /api/loans/{id}/generate-schedule  # Generate payment schedule
GET    /api/loans                    # List all loans
```

### Payments
```
POST   /api/payments/record          # Record payment
POST   /api/payments/reconcile       # Reconcile payment gateway callback
GET    /api/payments/{id}            # Get payment details
```

### Collections
```
GET    /api/collections/buckets      # Get bucket statistics
POST   /api/collections/assign       # Assign collector to schedule
GET    /api/collections/assignments  # List assignments
```

### Notifications
```
POST   /api/notifications/send       # Manual send notification
GET    /api/notifications/logs       # Get notification logs
```

### Reports
```
GET    /api/reports/aging            # Aging report
GET    /api/reports/recovery         # Recovery statistics
GET    /api/reports/daily-summary    # Daily summary
```

## 🧪 Testing

### Unit Tests
```powershell
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCodeCoverage=true
```

### Docker Testing Demo

After starting services with `docker-compose up -d`, run these commands to test the system:

#### 1. Create Test Customer
```powershell
docker exec -it collections-sqlserver /opt/mssql-tools18/bin/sqlcmd `
  -S localhost -U sa -P "YourStrong@Passw0rd" -C `
  -Q "USE CollectionsDB; INSERT INTO customers (name, nik, phone, email, address) VALUES ('John Doe', '3201234567890123', '+6281234567890', 'john@example.com', 'Jakarta'); SELECT SCOPE_IDENTITY() AS customer_id;"
```

#### 2. Create Test Loan
```powershell
docker exec -it collections-sqlserver /opt/mssql-tools18/bin/sqlcmd `
  -S localhost -U sa -P "YourStrong@Passw0rd" -C `
  -Q "USE CollectionsDB; INSERT INTO loans (customer_id, loan_number, product_type, principal_amount, outstanding_amount, disbursement_date, tenor_months, interest_rate_annual, status) VALUES (1, 'LN2025001', 'KTA', 10000000, 10000000, '2025-01-01', 12, 12.5, 'active'); SELECT SCOPE_IDENTITY() AS loan_id;"
```

#### 3. Generate Payment Schedule
```powershell
docker exec collections-api curl -s -X POST http://localhost:8080/api/loans/2/generate-schedule
# Expected: {"message":"Schedule generated successfully"}
```

#### 4. Update Bucket Classifications
```powershell
docker exec collections-api curl -s -X POST http://localhost:8080/api/collections/buckets/update
# Expected: {"message":"Buckets updated","updatedCount":10}
```

#### 5. Get Bucket Statistics
```powershell
docker exec collections-api curl -s http://localhost:8080/api/collections/buckets
# Expected: {"0":2,"1":1,"2":1,"3":1,"4":7}
```

#### 6. Verify Data in Database
```powershell
docker exec -it collections-sqlserver /opt/mssql-tools18/bin/sqlcmd `
  -S localhost -U sa -P "YourStrong@Passw0rd" -C `
  -Q "USE CollectionsDB; SELECT bucket, COUNT(*) as count, FORMAT(SUM(total_due), 'N2') as total_amount FROM loan_schedules GROUP BY bucket ORDER BY bucket;"
```

#### 7. Check Health Status
```powershell
docker exec collections-api curl -s http://localhost:8080/health
# Expected: Healthy
```

#### 8. Access Hangfire Dashboard
Open browser: http://localhost:8080/hangfire

### Testing from Host Machine (Docker Running)

Once containers are running, you can also test from your local machine:

```powershell
# Health check
curl http://localhost:8080/health

# Get bucket statistics
curl http://localhost:8080/api/collections/buckets

# Generate schedule (replace loan ID)
curl -X POST http://localhost:8080/api/loans/2/generate-schedule

# Update buckets
curl -X POST http://localhost:8080/api/collections/buckets/update
```

### Local Development Testing (Without Docker)

#### 1. Setup Database
```powershell
# Create database
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -C -Q "CREATE DATABASE CollectionsDB"

# Run schema script
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -C -i database/01_create_schema.sql

# Run seed data
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -C -i database/02_seed_data.sql
```

#### 2. Run Application
```powershell
cd src/CollectionsPaymentReminderSystem.API
dotnet run
```

#### 3. Test Endpoints

**Health Check:**
```powershell
curl https://localhost:7001/health
# or
Invoke-WebRequest -Uri https://localhost:7001/health -SkipCertificateCheck
```

**Create Test Data:**
```powershell
# Insert customer
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -C -Q "USE CollectionsDB; INSERT INTO customers (name, nik, phone, email, address) VALUES ('Jane Smith', '3201234567890124', '+6281234567891', 'jane@example.com', 'Bandung'); SELECT SCOPE_IDENTITY() AS customer_id;"

# Insert loan
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -C -Q "USE CollectionsDB; INSERT INTO loans (customer_id, loan_number, product_type, principal_amount, outstanding_amount, disbursement_date, tenor_months, interest_rate_annual, status) VALUES (2, 'LN2025002', 'Mortgage', 50000000, 50000000, '2025-01-01', 24, 9.5, 'active'); SELECT SCOPE_IDENTITY() AS loan_id;"
```

**Generate Payment Schedule:**
```powershell
curl -X POST https://localhost:7001/api/loans/3/generate-schedule -SkipCertificateCheck
# or using Invoke-WebRequest
Invoke-WebRequest -Uri https://localhost:7001/api/loans/3/generate-schedule -Method POST -SkipCertificateCheck
```

**Update Buckets:**
```powershell
curl -X POST https://localhost:7001/api/collections/buckets/update -SkipCertificateCheck
```

**Get Bucket Statistics:**
```powershell
curl https://localhost:7001/api/collections/buckets -SkipCertificateCheck
```

**Create and Record Payment:**
```powershell
# Create JSON payload
$paymentData = @{
    loan_schedule_id = 1
    payment_amount = 890828.63
    payment_date = "2025-02-01"
    payment_method = "transfer"
    reference_number = "TRF20250201001"
    notes = "Test payment"
} | ConvertTo-Json

# Send POST request
Invoke-WebRequest -Uri https://localhost:7001/api/payments/record `
  -Method POST `
  -ContentType "application/json" `
  -Body $paymentData `
  -SkipCertificateCheck
```

**Access Hangfire Dashboard:**
```
https://localhost:7001/hangfire
```

**Access Swagger UI:**
```
https://localhost:7001/swagger
```

#### 4. Verify Database
```powershell
# Check payment schedules
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -C -Q "USE CollectionsDB; SELECT loan_id, installment_no, due_date, principal_due, interest_due, total_due, status, bucket, days_past_due FROM loan_schedules ORDER BY loan_id, installment_no;"

# Check bucket distribution
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -C -Q "USE CollectionsDB; SELECT bucket, COUNT(*) as count, FORMAT(SUM(total_due), 'N2') as total_amount FROM loan_schedules WHERE status = 'pending' GROUP BY bucket ORDER BY bucket;"

# Check payments
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -C -Q "USE CollectionsDB; SELECT p.payment_id, l.loan_number, ls.installment_no, p.payment_amount, p.payment_date, p.payment_method, p.reference_number FROM payments p JOIN loan_schedules ls ON p.loan_schedule_id = ls.schedule_id JOIN loans l ON ls.loan_id = l.loan_id ORDER BY p.payment_date DESC;"

# Check notification logs
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -C -Q "USE CollectionsDB; SELECT TOP 10 notification_type, recipient, status, created_at, error_message FROM notification_logs ORDER BY created_at DESC;"
```

## 📊 Monitoring

### Serilog Logs
Logs are written to:
- Console (Development)
- File: `logs/app-{Date}.log`

### Hangfire Dashboard
Access: https://localhost:7001/hangfire
- View job queues
- Monitor job execution
- Retry failed jobs
- Real-time statistics

### Health Checks
```
GET /health
GET /health/ready
```

## 🔐 Security

- **Authentication**: Configure JWT/OAuth in `Program.cs`
- **Authorization**: Role-based access control (RBAC)
- **Data Encryption**: Sensitive fields encrypted at rest
- **API Rate Limiting**: Configured via middleware
- **Audit Logs**: All critical operations logged

## 📈 Performance Optimization

- **Batch Processing**: Process reminders in batches of 100
- **Redis Caching**: Cache bucket calculations
- **Database Indexing**: Optimized indexes on frequently queried columns
- **Async Operations**: All I/O operations are async
- **Connection Pooling**: EF Core connection pooling enabled

## 🛠️ Development

### Adding New Notification Provider
1. Implement `INotificationProvider` interface
2. Register in DI container (`Program.cs`)
3. Add configuration to `appsettings.json`

### Creating New Hangfire Job
1. Create job class in `Infrastructure/Jobs`
2. Implement job logic
3. Register in Hangfire configuration
4. Schedule in `Program.cs`


