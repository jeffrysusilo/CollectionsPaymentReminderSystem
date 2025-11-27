# Collections & Payment Reminder System - API Documentation

## Base URL
```
Development: https://localhost:7001
Production: https://api.collections.company.com
```

## Authentication
Currently uses open access. For production, implement:
- JWT Bearer Token
- API Key
- OAuth 2.0

## API Endpoints

### 1. Loans Management

#### Create New Loan
```http
POST /api/loans
Content-Type: application/json

{
  "customerId": 1,
  "loanNumber": "LN2025001",
  "productCode": "KTA",
  "principalAmount": 10000000,
  "startDate": "2025-01-01",
  "tenorMonths": 12,
  "interestRate": 12.5
}
```

**Response:**
```json
{
  "loanId": 1,
  "customerId": 1,
  "loanNumber": "LN2025001",
  "principalAmount": 10000000,
  "outstandingAmount": 10000000,
  "status": "active",
  "createdAt": "2025-11-27T10:00:00Z"
}
```

#### Get Loan Details
```http
GET /api/loans/{loanId}
```

**Response:**
```json
{
  "loanId": 1,
  "customer": {
    "customerId": 1,
    "name": "John Doe",
    "phone": "+6281234567890"
  },
  "loanSchedules": [
    {
      "scheduleId": 1,
      "installmentNo": 1,
      "dueDate": "2025-02-01",
      "principalDue": 833333.33,
      "interestDue": 104166.67,
      "totalDue": 937500.00,
      "status": "pending",
      "bucket": 0,
      "daysPastDue": 0
    }
  ]
}
```

#### Generate Payment Schedule
```http
POST /api/loans/{loanId}/generate-schedule
```

**Response:**
```json
{
  "message": "Schedule generated successfully"
}
```

### 2. Collections Management

#### Get Bucket Statistics
```http
GET /api/collections/buckets
```

**Response:**
```json
{
  "0": 150,    // Current
  "1": 25,     // 1-30 days
  "2": 15,     // 31-60 days
  "3": 8,      // 61-90 days
  "4": 5       // 90+ days
}
```

#### Manually Trigger Bucket Update
```http
POST /api/collections/buckets/update
```

**Response:**
```json
{
  "message": "Buckets updated",
  "updatedCount": 45
}
```

### 3. Health Checks

#### Application Health
```http
GET /health
```

**Response:**
```json
{
  "status": "Healthy",
  "totalDuration": "00:00:00.0156789",
  "entries": {
    "database": {
      "status": "Healthy",
      "duration": "00:00:00.0123456"
    }
  }
}
```

## Response Codes

| Code | Description |
|------|-------------|
| 200 | OK - Request successful |
| 201 | Created - Resource created |
| 400 | Bad Request - Invalid input |
| 404 | Not Found - Resource doesn't exist |
| 500 | Internal Server Error |

## Error Response Format
```json
{
  "error": "Error message description",
  "details": "Additional error details"
}
```

## Hangfire Dashboard

Access background jobs monitoring:
```
URL: https://localhost:7001/hangfire
Auth: Open (configure for production)
```

### Available Jobs
- `nightly-due-calculation` - Runs daily at 00:00 UTC
- `send-reminder-h-minus-3` - Runs daily at 09:00 UTC
- `send-reminder-h-day` - Runs daily at 09:30 UTC
- `send-reminder-h-plus-3` - Runs daily at 10:00 UTC

## Rate Limiting
- Default: 100 requests per minute per IP
- Configure in appsettings.json

## Logging
Logs are written to:
- Console (all environments)
- File: `logs/app-{Date}.log`
- Format: JSON structured logging

## Webhook Integration (Future)

### Payment Gateway Callback
```http
POST /api/payments/callback
Content-Type: application/json
X-Signature: {hmac-sha256-signature}

{
  "referenceNo": "PAY20250001",
  "amount": 937500,
  "status": "success",
  "timestamp": "2025-01-15T14:30:00Z"
}
```

## Testing with Postman

Import Postman collection:
```bash
# Available at: docs/postman-collection.json
```

## SDK Examples

### C# Client
```csharp
var client = new HttpClient 
{ 
    BaseAddress = new Uri("https://localhost:7001") 
};

var loan = new CreateLoanRequest
{
    CustomerId = 1,
    LoanNumber = "LN2025001",
    PrincipalAmount = 10000000,
    TenorMonths = 12,
    InterestRate = 12.5m
};

var response = await client.PostAsJsonAsync("/api/loans", loan);
var createdLoan = await response.Content.ReadFromJsonAsync<Loan>();
```

### Python Client
```python
import requests

url = "https://localhost:7001/api/loans"
loan = {
    "customerId": 1,
    "loanNumber": "LN2025001",
    "principalAmount": 10000000,
    "tenorMonths": 12,
    "interestRate": 12.5
}

response = requests.post(url, json=loan)
created_loan = response.json()
```

## Support

For API support, contact:
- Email: api-support@company.com
- Slack: #collections-api
