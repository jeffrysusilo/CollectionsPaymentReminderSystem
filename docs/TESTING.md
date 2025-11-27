# Testing Guide - Collections & Payment Reminder System

## Overview
This document provides comprehensive testing guidelines for the Collections & Payment Reminder System.

---

## Table of Contents
1. [Test Environment Setup](#test-environment-setup)
2. [Unit Testing](#unit-testing)
3. [Integration Testing](#integration-testing)
4. [API Testing](#api-testing)
5. [Load Testing](#load-testing)
6. [Test Data](#test-data)

---

## Test Environment Setup

### Install Testing Packages
```powershell
# Navigate to test project directory
cd tests/CollectionsPaymentReminderSystem.Tests

# Install required packages
dotnet add package xUnit
dotnet add package xUnit.runner.visualstudio
dotnet add package Moq
dotnet add package FluentAssertions
dotnet add package Microsoft.EntityFrameworkCore.InMemory
dotnet add package Testcontainers.MsSql
```

### Configure Test Database
```json
// appsettings.Testing.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=CollectionsDB_Test;User Id=sa;Password=Test@123;TrustServerCertificate=True"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning"
    }
  }
}
```

---

## Unit Testing

### LoanService Tests

Create `tests/CollectionsPaymentReminderSystem.Tests/Services/LoanServiceTests.cs`:

```csharp
using Xunit;
using Moq;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using CollectionsPaymentReminderSystem.Infrastructure.Data;
using CollectionsPaymentReminderSystem.Infrastructure.Services;
using CollectionsPaymentReminderSystem.Domain.Entities;

namespace CollectionsPaymentReminderSystem.Tests.Services;

public class LoanServiceTests : IDisposable
{
    private readonly CollectionsDbContext _context;
    private readonly LoanService _loanService;

    public LoanServiceTests()
    {
        var options = new DbContextOptionsBuilder<CollectionsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new CollectionsDbContext(options);
        _loanService = new LoanService(_context);
    }

    [Fact]
    public async Task CreateLoan_ValidData_ShouldCreateLoan()
    {
        // Arrange
        var customer = new Customer
        {
            Name = "John Doe",
            NIK = "1234567890123456",
            Phone = "+6281234567890",
            Email = "john@example.com"
        };
        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        var loan = new Loan
        {
            CustomerId = customer.CustomerId,
            LoanNumber = "LN2025001",
            ProductCode = "KTA",
            PrincipalAmount = 10000000,
            StartDate = new DateTime(2025, 1, 1),
            TenorMonths = 12,
            InterestRate = 12.5m,
            Status = "active"
        };

        // Act
        var result = await _loanService.CreateLoanAsync(loan);

        // Assert
        result.Should().NotBeNull();
        result.LoanId.Should().BeGreaterThan(0);
        result.LoanNumber.Should().Be("LN2025001");
        result.PrincipalAmount.Should().Be(10000000);
    }

    [Fact]
    public async Task GeneratePaymentSchedule_12Months_ShouldCreate12Installments()
    {
        // Arrange
        var customer = new Customer
        {
            Name = "Jane Doe",
            NIK = "9876543210987654",
            Phone = "+6289876543210",
            Email = "jane@example.com"
        };
        _context.Customers.Add(customer);

        var loan = new Loan
        {
            CustomerId = customer.CustomerId,
            LoanNumber = "LN2025002",
            ProductCode = "KTA",
            PrincipalAmount = 12000000,
            StartDate = DateTime.UtcNow,
            TenorMonths = 12,
            InterestRate = 10m,
            Status = "active"
        };
        _context.Loans.Add(loan);
        await _context.SaveChangesAsync();

        // Act
        await _loanService.GeneratePaymentScheduleAsync(loan.LoanId);

        // Assert
        var schedules = await _context.LoanSchedules
            .Where(s => s.LoanId == loan.LoanId)
            .ToListAsync();

        schedules.Should().HaveCount(12);
        schedules.Select(s => s.InstallmentNo).Should().BeEquivalentTo(Enumerable.Range(1, 12));
        
        // Verify total principal equals loan amount
        var totalPrincipal = schedules.Sum(s => s.PrincipalDue);
        totalPrincipal.Should().BeApproximately(12000000, 1); // Allow 1 rupiah rounding
    }

    [Theory]
    [InlineData(10000000, 12, 12.5)]
    [InlineData(5000000, 6, 10.0)]
    [InlineData(20000000, 24, 15.0)]
    public async Task GeneratePaymentSchedule_DifferentScenarios_ShouldCalculateCorrectly(
        decimal principal, int tenor, decimal rate)
    {
        // Arrange
        var customer = new Customer
        {
            Name = "Test User",
            NIK = Guid.NewGuid().ToString().Substring(0, 16),
            Phone = "+6281111111111",
            Email = "test@example.com"
        };
        _context.Customers.Add(customer);

        var loan = new Loan
        {
            CustomerId = customer.CustomerId,
            LoanNumber = $"LN{Guid.NewGuid().ToString().Substring(0, 8)}",
            ProductCode = "KTA",
            PrincipalAmount = principal,
            StartDate = DateTime.UtcNow,
            TenorMonths = tenor,
            InterestRate = rate,
            Status = "active"
        };
        _context.Loans.Add(loan);
        await _context.SaveChangesAsync();

        // Act
        await _loanService.GeneratePaymentScheduleAsync(loan.LoanId);

        // Assert
        var schedules = await _context.LoanSchedules
            .Where(s => s.LoanId == loan.LoanId)
            .ToListAsync();

        schedules.Should().HaveCount(tenor);
        
        // Verify annuity calculation
        var monthlyRate = rate / 100 / 12;
        var expectedMonthlyPayment = principal * monthlyRate / (1 - (decimal)Math.Pow(1 + (double)monthlyRate, -tenor));
        
        foreach (var schedule in schedules.Take(tenor - 1))
        {
            var totalDue = schedule.PrincipalDue + schedule.InterestDue;
            totalDue.Should().BeApproximately(expectedMonthlyPayment, 1);
        }
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
```

### BucketingService Tests

```csharp
using Xunit;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using CollectionsPaymentReminderSystem.Infrastructure.Data;
using CollectionsPaymentReminderSystem.Infrastructure.Services;
using CollectionsPaymentReminderSystem.Domain.Entities;

namespace CollectionsPaymentReminderSystem.Tests.Services;

public class BucketingServiceTests : IDisposable
{
    private readonly CollectionsDbContext _context;
    private readonly BucketingService _bucketingService;

    public BucketingServiceTests()
    {
        var options = new DbContextOptionsBuilder<CollectionsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new CollectionsDbContext(options);
        _bucketingService = new BucketingService(_context);
    }

    [Theory]
    [InlineData(0, 0)]    // Current
    [InlineData(15, 1)]   // 1-30 days
    [InlineData(45, 2)]   // 31-60 days
    [InlineData(75, 3)]   // 61-90 days
    [InlineData(120, 4)]  // 90+ days
    public async Task UpdateBuckets_DifferentDPD_ShouldClassifyCorrectly(int daysPastDue, int expectedBucket)
    {
        // Arrange
        var customer = new Customer
        {
            Name = "Test Customer",
            NIK = "1234567890123456",
            Phone = "+6281234567890",
            Email = "test@example.com"
        };
        _context.Customers.Add(customer);

        var loan = new Loan
        {
            CustomerId = customer.CustomerId,
            LoanNumber = "LN2025001",
            ProductCode = "KTA",
            PrincipalAmount = 10000000,
            Status = "active"
        };
        _context.Loans.Add(loan);

        var schedule = new LoanSchedule
        {
            LoanId = loan.LoanId,
            InstallmentNo = 1,
            DueDate = DateTime.UtcNow.AddDays(-daysPastDue),
            PrincipalDue = 800000,
            InterestDue = 100000,
            Status = "pending"
        };
        _context.LoanSchedules.Add(schedule);
        await _context.SaveChangesAsync();

        // Act
        await _bucketingService.UpdateBucketsAsync();

        // Assert
        var updatedSchedule = await _context.LoanSchedules.FindAsync(schedule.ScheduleId);
        updatedSchedule!.Bucket.Should().Be(expectedBucket);
        updatedSchedule.DaysPastDue.Should().Be(daysPastDue);
    }

    [Fact]
    public async Task UpdateBuckets_OverdueSchedule_ShouldCalculateLateFee()
    {
        // Arrange
        var customer = new Customer
        {
            Name = "Test Customer",
            NIK = "1234567890123456",
            Phone = "+6281234567890",
            Email = "test@example.com"
        };
        _context.Customers.Add(customer);

        var loan = new Loan
        {
            CustomerId = customer.CustomerId,
            LoanNumber = "LN2025001",
            ProductCode = "KTA",
            PrincipalAmount = 10000000,
            Status = "active"
        };
        _context.Loans.Add(loan);

        var schedule = new LoanSchedule
        {
            LoanId = loan.LoanId,
            InstallmentNo = 1,
            DueDate = DateTime.UtcNow.AddDays(-10), // 10 days overdue
            PrincipalDue = 800000,
            InterestDue = 100000,
            LateFee = 0,
            Status = "pending"
        };
        _context.LoanSchedules.Add(schedule);
        await _context.SaveChangesAsync();

        // Act
        await _bucketingService.UpdateBucketsAsync();

        // Assert
        var updatedSchedule = await _context.LoanSchedules.FindAsync(schedule.ScheduleId);
        var expectedLateFee = (800000 + 100000) * 0.05m; // 5% of total due
        updatedSchedule!.LateFee.Should().Be(Math.Min(expectedLateFee, 500000)); // Max 500k
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
```

### Run Unit Tests
```powershell
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover

# Run specific test class
dotnet test --filter "FullyQualifiedName~LoanServiceTests"
```

---

## Integration Testing

### Database Integration Tests

```csharp
using Xunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using Microsoft.EntityFrameworkCore;
using CollectionsPaymentReminderSystem.Infrastructure.Data;

namespace CollectionsPaymentReminderSystem.Tests.Integration;

public class DatabaseIntegrationTests : IAsyncLifetime
{
    private readonly MsSqlContainer _msSqlContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private CollectionsDbContext _context = null!;

    public async Task InitializeAsync()
    {
        await _msSqlContainer.StartAsync();

        var options = new DbContextOptionsBuilder<CollectionsDbContext>()
            .UseSqlServer(_msSqlContainer.GetConnectionString())
            .Options;

        _context = new CollectionsDbContext(options);
        await _context.Database.EnsureCreatedAsync();
    }

    [Fact]
    public async Task Database_CreateCustomer_ShouldPersist()
    {
        // Arrange
        var customer = new Customer
        {
            Name = "Integration Test User",
            NIK = "9999999999999999",
            Phone = "+6289999999999",
            Email = "integration@test.com",
            Address = "Test Address"
        };

        // Act
        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        // Assert
        var savedCustomer = await _context.Customers
            .FirstOrDefaultAsync(c => c.NIK == "9999999999999999");

        savedCustomer.Should().NotBeNull();
        savedCustomer!.Name.Should().Be("Integration Test User");
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _msSqlContainer.DisposeAsync();
    }
}
```

---

## API Testing

### Postman Collection

Create `tests/postman-collection.json`:

```json
{
  "info": {
    "name": "Collections API Tests",
    "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
  },
  "item": [
    {
      "name": "Health Check",
      "request": {
        "method": "GET",
        "header": [],
        "url": {
          "raw": "{{baseUrl}}/health",
          "host": ["{{baseUrl}}"],
          "path": ["health"]
        }
      },
      "event": [
        {
          "listen": "test",
          "script": {
            "exec": [
              "pm.test(\"Status is 200\", function () {",
              "    pm.response.to.have.status(200);",
              "});",
              "",
              "pm.test(\"Health status is Healthy\", function () {",
              "    var jsonData = pm.response.json();",
              "    pm.expect(jsonData.status).to.eql(\"Healthy\");",
              "});"
            ]
          }
        }
      ]
    },
    {
      "name": "Create Loan",
      "request": {
        "method": "POST",
        "header": [
          {
            "key": "Content-Type",
            "value": "application/json"
          }
        ],
        "body": {
          "mode": "raw",
          "raw": "{\n  \"customerId\": 1,\n  \"loanNumber\": \"LN2025001\",\n  \"productCode\": \"KTA\",\n  \"principalAmount\": 10000000,\n  \"startDate\": \"2025-01-01\",\n  \"tenorMonths\": 12,\n  \"interestRate\": 12.5\n}"
        },
        "url": {
          "raw": "{{baseUrl}}/api/loans",
          "host": ["{{baseUrl}}"],
          "path": ["api", "loans"]
        }
      },
      "event": [
        {
          "listen": "test",
          "script": {
            "exec": [
              "pm.test(\"Status is 200\", function () {",
              "    pm.response.to.have.status(200);",
              "});",
              "",
              "pm.test(\"Loan created with ID\", function () {",
              "    var jsonData = pm.response.json();",
              "    pm.expect(jsonData.loanId).to.be.a('number');",
              "    pm.environment.set(\"loanId\", jsonData.loanId);",
              "});"
            ]
          }
        }
      ]
    },
    {
      "name": "Generate Payment Schedule",
      "request": {
        "method": "POST",
        "header": [],
        "url": {
          "raw": "{{baseUrl}}/api/loans/{{loanId}}/generate-schedule",
          "host": ["{{baseUrl}}"],
          "path": ["api", "loans", "{{loanId}}", "generate-schedule"]
        }
      },
      "event": [
        {
          "listen": "test",
          "script": {
            "exec": [
              "pm.test(\"Schedule generated successfully\", function () {",
              "    pm.response.to.have.status(200);",
              "});"
            ]
          }
        }
      ]
    }
  ],
  "variable": [
    {
      "key": "baseUrl",
      "value": "https://localhost:7001"
    }
  ]
}
```

### Run Postman Tests
```powershell
# Install Newman (Postman CLI)
npm install -g newman

# Run collection
newman run tests/postman-collection.json

# Run with environment
newman run tests/postman-collection.json -e tests/postman-environment.json

# Generate HTML report
newman run tests/postman-collection.json -r htmlextra --reporter-htmlextra-export report.html
```

---

## Load Testing

### Using K6

Create `tests/load-test.js`:

```javascript
import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '30s', target: 20 },  // Ramp up to 20 users
    { duration: '1m', target: 20 },   // Stay at 20 users
    { duration: '30s', target: 0 },   // Ramp down
  ],
  thresholds: {
    http_req_duration: ['p(95)<500'], // 95% of requests should be below 500ms
    http_req_failed: ['rate<0.01'],   // Error rate should be below 1%
  },
};

export default function () {
  // Health check
  const healthRes = http.get('https://localhost:7001/health');
  check(healthRes, {
    'health check status is 200': (r) => r.status === 200,
  });

  sleep(1);

  // Get bucket statistics
  const bucketsRes = http.get('https://localhost:7001/api/collections/buckets');
  check(bucketsRes, {
    'buckets API status is 200': (r) => r.status === 200,
    'response has bucket data': (r) => Object.keys(r.json()).length > 0,
  });

  sleep(1);
}
```

Run load test:
```powershell
k6 run tests/load-test.js
```

---

## Test Data

### Seed Test Data

Create `tests/test-data.sql`:

```sql
-- Insert test customers
INSERT INTO customers (name, nik, phone, email, address)
VALUES 
('Test Customer 1', '1111111111111111', '+6281111111111', 'test1@example.com', 'Address 1'),
('Test Customer 2', '2222222222222222', '+6282222222222', 'test2@example.com', 'Address 2'),
('Test Customer 3', '3333333333333333', '+6283333333333', 'test3@example.com', 'Address 3');

-- Insert test loans
DECLARE @CustomerId1 INT = (SELECT customer_id FROM customers WHERE nik = '1111111111111111');
DECLARE @CustomerId2 INT = (SELECT customer_id FROM customers WHERE nik = '2222222222222222');

INSERT INTO loans (customer_id, loan_number, product_code, principal_amount, start_date, tenor_months, interest_rate, status)
VALUES 
(@CustomerId1, 'TEST001', 'KTA', 10000000, '2025-01-01', 12, 12.5, 'active'),
(@CustomerId2, 'TEST002', 'KTA', 5000000, '2025-01-15', 6, 10.0, 'active');
```

---

## Continuous Integration

### GitHub Actions Workflow

Create `.github/workflows/test.yml`:

```yaml
name: Run Tests

on:
  push:
    branches: [ main, develop ]
  pull_request:
    branches: [ main ]

jobs:
  test:
    runs-on: ubuntu-latest
    
    services:
      sqlserver:
        image: mcr.microsoft.com/mssql/server:2022-latest
        env:
          ACCEPT_EULA: Y
          SA_PASSWORD: Test@123
        ports:
          - 1433:1433

    steps:
    - uses: actions/checkout@v3
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: 8.0.x
    
    - name: Restore dependencies
      run: dotnet restore
    
    - name: Build
      run: dotnet build --no-restore
    
    - name: Run Unit Tests
      run: dotnet test --no-build --verbosity normal
    
    - name: Run Integration Tests
      run: dotnet test --no-build --filter "Category=Integration"
      env:
        ConnectionStrings__DefaultConnection: "Server=localhost;Database=CollectionsDB_Test;User Id=sa;Password=Test@123;TrustServerCertificate=True"
```

---

## Test Coverage Report

```powershell
# Generate coverage report
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover /p:CoverletOutput=./coverage/

# Generate HTML report
reportgenerator -reports:./coverage/coverage.opencover.xml -targetdir:./coverage/report -reporttypes:Html

# Open report
Start-Process ./coverage/report/index.html
```

---

## Best Practices

1. **Arrange-Act-Assert**: Follow AAA pattern in all tests
2. **Test Isolation**: Each test should be independent
3. **Descriptive Names**: Use `Method_Scenario_ExpectedBehavior` naming
4. **Test Data**: Use builders or fixtures for complex test data
5. **Mock External Dependencies**: Use Moq for third-party services
6. **Coverage Goals**: Aim for >80% code coverage
7. **Fast Tests**: Keep unit tests under 100ms
8. **Clean Up**: Dispose resources properly (IDisposable pattern)