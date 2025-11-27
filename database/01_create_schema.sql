-- Collections & Payment Reminder System
-- Database Schema Script
-- Target: SQL Server 2019+

USE master;
GO

-- Create database if not exists
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'CollectionsDB')
BEGIN
    CREATE DATABASE CollectionsDB;
END
GO

USE CollectionsDB;
GO

SET QUOTED_IDENTIFIER ON;
GO

-- =============================================================================
-- CUSTOMERS TABLE
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[customers]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[customers] (
    [customer_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [name] NVARCHAR(200) NOT NULL,
    [nik] VARCHAR(30),
    [phone] VARCHAR(30),
    [email] VARCHAR(100),
    [address] NVARCHAR(500),
    [blacklisted_flag] BIT DEFAULT 0 NOT NULL,
    [created_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [updated_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    CONSTRAINT [UQ_customers_nik] UNIQUE ([nik]),
    INDEX [IX_customers_phone] ([phone]),
    INDEX [IX_customers_email] ([email])
);
END
GO

-- =============================================================================
-- LOANS TABLE
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[loans]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[loans] (
    [loan_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [customer_id] BIGINT NOT NULL,
    [loan_number] VARCHAR(50) NOT NULL,
    [product_code] VARCHAR(50),
    [principal_amount] DECIMAL(18,2) NOT NULL,
    [outstanding_amount] DECIMAL(18,2) NOT NULL,
    [start_date] DATE NOT NULL,
    [end_date] DATE,
    [tenor_months] INT NOT NULL,
    [interest_rate] DECIMAL(5,2) NOT NULL,
    [status] VARCHAR(30) DEFAULT 'active' NOT NULL, -- active, paid_off, written_off, restructured
    [created_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [updated_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    CONSTRAINT [FK_loans_customers] FOREIGN KEY ([customer_id]) 
        REFERENCES [dbo].[customers]([customer_id]),
    CONSTRAINT [UQ_loans_loan_number] UNIQUE ([loan_number]),
    INDEX [IX_loans_customer_id] ([customer_id]),
    INDEX [IX_loans_status] ([status]),
    INDEX [IX_loans_start_date] ([start_date])
);
END
GO

-- =============================================================================
-- LOAN_SCHEDULES TABLE
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[loan_schedules]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[loan_schedules] (
    [schedule_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [loan_id] BIGINT NOT NULL,
    [installment_no] INT NOT NULL,
    [due_date] DATE NOT NULL,
    [principal_due] DECIMAL(18,2) NOT NULL,
    [interest_due] DECIMAL(18,2) NOT NULL,
    [total_due] AS ([principal_due] + [interest_due]) PERSISTED,
    [status] VARCHAR(20) DEFAULT 'pending' NOT NULL, -- pending, paid, partial, waived
    [paid_amount] DECIMAL(18,2) DEFAULT 0 NOT NULL,
    [paid_at] DATETIME2 NULL,
    [bucket] INT DEFAULT 0 NOT NULL, -- 0 = current, 1-30, 31-60, 61-90, 90+
    [days_past_due] INT DEFAULT 0 NOT NULL,
    [late_fee] DECIMAL(18,2) DEFAULT 0 NOT NULL,
    [created_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [updated_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    CONSTRAINT [FK_loan_schedules_loans] FOREIGN KEY ([loan_id]) 
        REFERENCES [dbo].[loans]([loan_id]),
    CONSTRAINT [UQ_loan_schedules_loan_installment] UNIQUE ([loan_id], [installment_no]),
    INDEX [IX_loan_schedules_due_date] ([due_date]),
    INDEX [IX_loan_schedules_status] ([status]),
    INDEX [IX_loan_schedules_bucket] ([bucket])
);
END
GO

-- =============================================================================
-- PAYMENTS TABLE
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[payments]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[payments] (
    [payment_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [loan_id] BIGINT NOT NULL,
    [schedule_id] BIGINT NULL,
    [amount] DECIMAL(18,2) NOT NULL,
    [method] VARCHAR(50), -- bank_transfer, cash, va, ewallet
    [reference_no] VARCHAR(100),
    [payment_date] DATETIME2 NOT NULL,
    [status] VARCHAR(30) DEFAULT 'pending' NOT NULL, -- pending, success, failed, reversed
    [notes] NVARCHAR(500),
    [created_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [updated_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    CONSTRAINT [FK_payments_loans] FOREIGN KEY ([loan_id]) 
        REFERENCES [dbo].[loans]([loan_id]),
    CONSTRAINT [FK_payments_schedules] FOREIGN KEY ([schedule_id]) 
        REFERENCES [dbo].[loan_schedules]([schedule_id]),
    INDEX [IX_payments_loan_id] ([loan_id]),
    INDEX [IX_payments_reference_no] ([reference_no]),
    INDEX [IX_payments_payment_date] ([payment_date]),
    INDEX [IX_payments_status] ([status])
);
END
GO

-- =============================================================================
-- COLLECTORS TABLE
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[collectors]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[collectors] (
    [collector_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [name] NVARCHAR(200) NOT NULL,
    [employee_id] VARCHAR(50),
    [region] VARCHAR(100),
    [phone] VARCHAR(30),
    [email] VARCHAR(100),
    [is_active] BIT DEFAULT 1 NOT NULL,
    [created_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [updated_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    INDEX [IX_collectors_region] ([region]),
    INDEX [IX_collectors_is_active] ([is_active])
);
END
GO

-- =============================================================================
-- COLLECTOR_ASSIGNMENTS TABLE
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[collector_assignments]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[collector_assignments] (
    [assignment_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [schedule_id] BIGINT NOT NULL,
    [collector_id] BIGINT NOT NULL,
    [assigned_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [status] VARCHAR(20) DEFAULT 'open' NOT NULL, -- open, closed, escalated
    [notes] NVARCHAR(1000),
    [last_contact_date] DATETIME2 NULL,
    [next_follow_up_date] DATETIME2 NULL,
    [created_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [updated_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    CONSTRAINT [FK_collector_assignments_schedules] FOREIGN KEY ([schedule_id]) 
        REFERENCES [dbo].[loan_schedules]([schedule_id]),
    CONSTRAINT [FK_collector_assignments_collectors] FOREIGN KEY ([collector_id]) 
        REFERENCES [dbo].[collectors]([collector_id]),
    INDEX [IX_collector_assignments_collector_id] ([collector_id]),
    INDEX [IX_collector_assignments_status] ([status])
);
END
GO

-- =============================================================================
-- NOTIFICATION_TEMPLATES TABLE
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[notification_templates]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[notification_templates] (
    [template_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [name] VARCHAR(100) NOT NULL,
    [channel] VARCHAR(20) NOT NULL, -- whatsapp, sms, email
    [event_type] VARCHAR(50) NOT NULL, -- h_minus_3, h_day, h_plus_3, h_plus_7, custom
    [subject] NVARCHAR(200),
    [body] NVARCHAR(MAX) NOT NULL,
    [variables] NVARCHAR(500), -- JSON array: ["name", "due_date", "amount"]
    [is_active] BIT DEFAULT 1 NOT NULL,
    [created_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [updated_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    INDEX [IX_notification_templates_channel] ([channel]),
    INDEX [IX_notification_templates_event_type] ([event_type])
);
END
GO

-- =============================================================================
-- NOTIFICATION_LOGS TABLE
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[notification_logs]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[notification_logs] (
    [log_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [schedule_id] BIGINT NULL,
    [loan_id] BIGINT NOT NULL,
    [template_id] BIGINT NULL,
    [channel] VARCHAR(20) NOT NULL,
    [recipient] VARCHAR(200) NOT NULL,
    [subject] NVARCHAR(200),
    [message] NVARCHAR(MAX) NOT NULL,
    [status] VARCHAR(20) DEFAULT 'pending' NOT NULL, -- pending, sent, failed, delivered
    [external_id] VARCHAR(200), -- Provider's message ID (Twilio, WhatsApp)
    [sent_at] DATETIME2 NULL,
    [delivered_at] DATETIME2 NULL,
    [error_message] NVARCHAR(500),
    [retry_count] INT DEFAULT 0 NOT NULL,
    [created_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [updated_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    CONSTRAINT [FK_notification_logs_schedules] FOREIGN KEY ([schedule_id]) 
        REFERENCES [dbo].[loan_schedules]([schedule_id]),
    CONSTRAINT [FK_notification_logs_loans] FOREIGN KEY ([loan_id]) 
        REFERENCES [dbo].[loans]([loan_id]),
    CONSTRAINT [FK_notification_logs_templates] FOREIGN KEY ([template_id]) 
        REFERENCES [dbo].[notification_templates]([template_id]),
    INDEX [IX_notification_logs_schedule_id] ([schedule_id]),
    INDEX [IX_notification_logs_status] ([status]),
    INDEX [IX_notification_logs_sent_at] ([sent_at])
);
END
GO

-- =============================================================================
-- JOB_AUDIT_LOGS TABLE
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[job_audit_logs]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[job_audit_logs] (
    [log_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [job_name] VARCHAR(200) NOT NULL,
    [job_type] VARCHAR(100), -- reminder, bucketing, escalation
    [payload] NVARCHAR(MAX),
    [status] VARCHAR(20) NOT NULL, -- running, success, failed
    [records_processed] INT DEFAULT 0,
    [run_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [completed_at] DATETIME2 NULL,
    [duration_ms] BIGINT NULL,
    [error_message] NVARCHAR(MAX),
    INDEX [IX_job_audit_logs_job_name] ([job_name]),
    INDEX [IX_job_audit_logs_run_at] ([run_at]),
    INDEX [IX_job_audit_logs_status] ([status])
);
END
GO

-- =============================================================================
-- CONFIGURATION TABLE (for system settings)
-- =============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[system_configurations]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[system_configurations] (
    [config_id] BIGINT PRIMARY KEY IDENTITY(1,1),
    [config_key] VARCHAR(100) NOT NULL,
    [config_value] NVARCHAR(500),
    [description] NVARCHAR(500),
    [created_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    [updated_at] DATETIME2 DEFAULT GETUTCDATE() NOT NULL,
    CONSTRAINT [UQ_system_configurations_key] UNIQUE ([config_key])
);
END
GO

PRINT 'Database schema created successfully.';
GO
