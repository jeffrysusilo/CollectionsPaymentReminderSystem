# Deployment Guide - Collections & Payment Reminder System

## Table of Contents
1. [Prerequisites](#prerequisites)
2. [Local Development Setup](#local-development-setup)
3. [Docker Deployment](#docker-deployment)
4. [Production Deployment](#production-deployment)
5. [Monitoring & Maintenance](#monitoring--maintenance)

---

## Prerequisites

### Required Software
- .NET 8 SDK or later
- SQL Server 2019+ (or SQL Server Express)
- Docker Desktop (for containerized deployment)
- Git

### Optional Tools
- Visual Studio 2022 / VS Code
- SQL Server Management Studio (SSMS)
- Azure CLI (for cloud deployment)
- Postman (API testing)

---

## Local Development Setup

### Step 1: Clone Repository
```powershell
git clone https://github.com/your-org/collections-payment-reminder.git
cd collections-payment-reminder
```

### Step 2: Database Setup

#### Option A: SQL Server Local Instance
```powershell
# Create database
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -Q "CREATE DATABASE CollectionsDB"

# Run schema script
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -d CollectionsDB -i database/01_create_schema.sql

# Seed initial data
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -d CollectionsDB -i database/02_seed_data.sql
```

#### Option B: Docker SQL Server
```powershell
# Start SQL Server container
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong@Passw0rd" `
  -p 1433:1433 --name sqlserver `
  -d mcr.microsoft.com/mssql/server:2022-latest

# Wait 30 seconds for SQL to start, then run scripts
Start-Sleep -Seconds 30
docker exec -it sqlserver /opt/mssql-tools/bin/sqlcmd `
  -S localhost -U sa -P "YourStrong@Passw0rd" `
  -Q "CREATE DATABASE CollectionsDB"
```

### Step 3: Configure Environment

Create `.env` file in project root:
```bash
# Database
ConnectionStrings__DefaultConnection=Server=localhost;Database=CollectionsDB;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True

# Twilio (for SMS/WhatsApp)
Twilio__AccountSid=your_account_sid
Twilio__AuthToken=your_auth_token
Twilio__PhoneNumber=+1234567890
Twilio__WhatsAppNumber=whatsapp:+1234567890

# SMTP (for Email)
Smtp__Host=smtp.gmail.com
Smtp__Port=587
Smtp__Username=your-email@gmail.com
Smtp__Password=your-app-password
Smtp__EnableSsl=true
Smtp__FromEmail=noreply@company.com
Smtp__FromName=Collections System

# Redis (optional for caching)
Redis__ConnectionString=localhost:6379
```

### Step 4: Restore & Build
```powershell
cd src/CollectionsPaymentReminderSystem.API
dotnet restore
dotnet build
```

### Step 5: Run Application
```powershell
dotnet run
```

Access:
- API: https://localhost:7001
- Swagger: https://localhost:7001/swagger
- Hangfire Dashboard: https://localhost:7001/hangfire

---

## Docker Deployment

### Step 1: Build Images
```powershell
# Build API image
docker build -t collections-api:latest -f Dockerfile .
```

### Step 2: Configure Environment
```powershell
# Copy and edit .env file
Copy-Item .env.example .env
# Edit .env with your actual credentials
```

### Step 3: Start Services
```powershell
# Start all services (SQL Server, Redis, API)
docker-compose up -d

# View logs
docker-compose logs -f api

# Check service status
docker-compose ps
```

### Step 4: Initialize Database
```powershell
# Execute SQL scripts inside container
docker exec -it collections-sqlserver /opt/mssql-tools/bin/sqlcmd `
  -S localhost -U sa -P "YourStrong@Passw0rd" `
  -Q "CREATE DATABASE CollectionsDB"

docker cp database/01_create_schema.sql collections-sqlserver:/tmp/
docker exec -it collections-sqlserver /opt/mssql-tools/bin/sqlcmd `
  -S localhost -U sa -P "YourStrong@Passw0rd" `
  -d CollectionsDB -i /tmp/01_create_schema.sql

docker cp database/02_seed_data.sql collections-sqlserver:/tmp/
docker exec -it collections-sqlserver /opt/mssql-tools/bin/sqlcmd `
  -S localhost -U sa -P "YourStrong@Passw0rd" `
  -d CollectionsDB -i /tmp/02_seed_data.sql
```

### Step 5: Verify Deployment
```powershell
# Health check
Invoke-WebRequest http://localhost:8080/health

# Access Swagger
Start-Process http://localhost:8080/swagger

# Access Hangfire Dashboard
Start-Process http://localhost:8080/hangfire
```

---

## Production Deployment

### Azure App Service + Azure SQL

#### Step 1: Create Azure Resources
```powershell
# Login to Azure
az login

# Create resource group
az group create --name rg-collections-prod --location southeastasia

# Create Azure SQL Database
az sql server create `
  --name sql-collections-prod `
  --resource-group rg-collections-prod `
  --location southeastasia `
  --admin-user sqladmin `
  --admin-password "YourStrong@Passw0rd123"

az sql db create `
  --resource-group rg-collections-prod `
  --server sql-collections-prod `
  --name CollectionsDB `
  --service-objective S0

# Create App Service Plan
az appservice plan create `
  --name plan-collections-prod `
  --resource-group rg-collections-prod `
  --sku P1V2 `
  --is-linux

# Create Web App
az webapp create `
  --resource-group rg-collections-prod `
  --plan plan-collections-prod `
  --name app-collections-prod `
  --runtime "DOTNETCORE:8.0"
```

#### Step 2: Configure App Settings
```powershell
# Set connection string
az webapp config connection-string set `
  --resource-group rg-collections-prod `
  --name app-collections-prod `
  --connection-string-type SQLAzure `
  --settings DefaultConnection="Server=tcp:sql-collections-prod.database.windows.net,1433;Database=CollectionsDB;User ID=sqladmin;Password=YourStrong@Passw0rd123;Encrypt=True;"

# Set application settings
az webapp config appsettings set `
  --resource-group rg-collections-prod `
  --name app-collections-prod `
  --settings `
    Twilio__AccountSid="your_sid" `
    Twilio__AuthToken="your_token" `
    Smtp__Host="smtp.gmail.com"
```

#### Step 3: Deploy Application
```powershell
# Build and publish
cd src/CollectionsPaymentReminderSystem.API
dotnet publish -c Release -o ./publish

# Create deployment package
Compress-Archive -Path ./publish/* -DestinationPath deploy.zip

# Deploy to Azure
az webapp deployment source config-zip `
  --resource-group rg-collections-prod `
  --name app-collections-prod `
  --src deploy.zip
```

#### Step 4: Initialize Database
```powershell
# Connect to Azure SQL and run scripts
sqlcmd -S sql-collections-prod.database.windows.net `
  -d CollectionsDB `
  -U sqladmin `
  -P "YourStrong@Passw0rd123" `
  -i database/01_create_schema.sql

sqlcmd -S sql-collections-prod.database.windows.net `
  -d CollectionsDB `
  -U sqladmin `
  -P "YourStrong@Passw0rd123" `
  -i database/02_seed_data.sql
```

### AWS Deployment (ECS + RDS)

#### Step 1: Create RDS Instance
```bash
aws rds create-db-instance \
  --db-instance-identifier collections-db-prod \
  --db-instance-class db.t3.medium \
  --engine sqlserver-se \
  --master-username admin \
  --master-user-password YourStrong@Passw0rd \
  --allocated-storage 100
```

#### Step 2: Push Docker Image to ECR
```bash
# Authenticate to ECR
aws ecr get-login-password --region ap-southeast-1 | docker login --username AWS --password-stdin {account-id}.dkr.ecr.ap-southeast-1.amazonaws.com

# Tag and push image
docker tag collections-api:latest {account-id}.dkr.ecr.ap-southeast-1.amazonaws.com/collections-api:latest
docker push {account-id}.dkr.ecr.ap-southeast-1.amazonaws.com/collections-api:latest
```

#### Step 3: Create ECS Service
```bash
# Create ECS cluster
aws ecs create-cluster --cluster-name collections-prod

# Register task definition (use task-definition.json)
aws ecs register-task-definition --cli-input-json file://aws/task-definition.json

# Create service
aws ecs create-service \
  --cluster collections-prod \
  --service-name collections-api \
  --task-definition collections-api:1 \
  --desired-count 2 \
  --load-balancer targetGroupArn=arn:aws:...,containerName=api,containerPort=8080
```

---

## Monitoring & Maintenance

### Health Checks
```powershell
# Check application health
Invoke-WebRequest https://your-domain.com/health

# Check Hangfire jobs
Invoke-WebRequest https://your-domain.com/hangfire
```

### Logging
```powershell
# View application logs
docker-compose logs -f api

# Azure logs
az webapp log tail --name app-collections-prod --resource-group rg-collections-prod

# AWS logs (CloudWatch)
aws logs tail /ecs/collections-api --follow
```

### Database Backup
```powershell
# Local SQL Server
sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" `
  -Q "BACKUP DATABASE CollectionsDB TO DISK = '/var/opt/mssql/backup/CollectionsDB.bak'"

# Azure SQL (automatic backups enabled)
az sql db show-backup-long-term-retention-policy `
  --resource-group rg-collections-prod `
  --server sql-collections-prod `
  --database CollectionsDB
```

### Scheduled Jobs Monitoring
Access Hangfire Dashboard:
- Local: https://localhost:7001/hangfire
- Production: https://your-domain.com/hangfire

Monitor:
- Job execution history
- Failed jobs (retry automatically)
- Job duration trends
- Server status

### Performance Tuning

#### Database Indexes
```sql
-- Check missing indexes
SELECT * FROM sys.dm_db_missing_index_details;

-- Create index on frequently queried columns
CREATE INDEX IX_LoanSchedule_DueDate_Status 
ON loan_schedules(due_date, status);
```

#### Redis Caching
Enable Redis for performance:
```json
{
  "Redis": {
    "ConnectionString": "your-redis-connection",
    "EnableCaching": true,
    "CacheExpiration": 300
  }
}
```

### Security Checklist
- [ ] Change default SQL passwords
- [ ] Enable HTTPS only
- [ ] Configure CORS for specific domains
- [ ] Implement JWT authentication
- [ ] Secure Hangfire Dashboard with authorization
- [ ] Enable Azure Key Vault for secrets
- [ ] Set up Web Application Firewall (WAF)
- [ ] Enable Azure AD authentication
- [ ] Configure rate limiting
- [ ] Enable application logging (not verbose in production)

### Troubleshooting

#### Application Won't Start
```powershell
# Check logs
docker logs collections-api

# Verify database connection
dotnet run -- --urls "https://localhost:7001" --environment Development
```

#### Jobs Not Running
- Check Hangfire Dashboard for errors
- Verify database connectivity
- Check server timezone configuration
- Review job audit logs table

#### Notifications Not Sending
- Verify Twilio credentials
- Check notification_logs table for errors
- Test SMTP connection separately
- Review rate limiting settings

---

## Rollback Procedure

### Docker Deployment
```powershell
# Rollback to previous version
docker-compose down
docker pull collections-api:previous-version
docker-compose up -d
```

### Azure App Service
```powershell
# List deployment slots
az webapp deployment slot list --name app-collections-prod --resource-group rg-collections-prod

# Swap slots (blue-green deployment)
az webapp deployment slot swap --slot staging --name app-collections-prod --resource-group rg-collections-prod
```

---

## Support

For deployment issues:
- Technical Lead: tech-lead@company.com
- DevOps Team: devops@company.com
- On-call: +62-xxx-xxx-xxxx
