-- Seed Data for Collections & Payment Reminder System
USE CollectionsDB;
GO

-- =============================================================================
-- INSERT SAMPLE COLLECTORS
-- =============================================================================
SET IDENTITY_INSERT [dbo].[collectors] ON;

IF NOT EXISTS (SELECT 1 FROM [dbo].[collectors])
BEGIN
    INSERT INTO [dbo].[collectors] 
        ([collector_id], [name], [employee_id], [region], [phone], [email], [is_active])
    VALUES
        (1, 'Budi Santoso', 'EMP001', 'Jakarta', '08123456789', 'budi@company.com', 1),
        (2, 'Siti Nurhaliza', 'EMP002', 'Bandung', '08234567890', 'siti@company.com', 1),
        (3, 'Ahmad Rizki', 'EMP003', 'Surabaya', '08345678901', 'ahmad@company.com', 1);
END

SET IDENTITY_INSERT [dbo].[collectors] OFF;
GO

-- =============================================================================
-- INSERT NOTIFICATION TEMPLATES
-- =============================================================================
SET IDENTITY_INSERT [dbo].[notification_templates] ON;

IF NOT EXISTS (SELECT 1 FROM [dbo].[notification_templates])
BEGIN
    -- WhatsApp Templates
    INSERT INTO [dbo].[notification_templates] 
        ([template_id], [name], [channel], [event_type], [subject], [body], [variables], [is_active])
    VALUES
        (1, 'Reminder H-3', 'whatsapp', 'h_minus_3', NULL, 
         'Halo {{name}},\n\nKami mengingatkan bahwa pembayaran angsuran Anda sebesar Rp {{amount}} akan jatuh tempo pada {{due_date}}.\n\nMohon lakukan pembayaran tepat waktu.\n\nTerima kasih.',
         '["name", "amount", "due_date"]', 1),
        
        (2, 'Reminder H-Day', 'whatsapp', 'h_day', NULL,
         'Halo {{name}},\n\nPembayaran angsuran Anda sebesar Rp {{amount}} jatuh tempo HARI INI ({{due_date}}).\n\nBayar sekarang: {{payment_link}}\n\nTerima kasih.',
         '["name", "amount", "due_date", "payment_link"]', 1),
        
        (3, 'Reminder H+3', 'whatsapp', 'h_plus_3', NULL,
         'Halo {{name}},\n\nPembayaran angsuran Anda sebesar Rp {{amount}} telah melewati jatuh tempo {{days_overdue}} hari.\n\nSegera lakukan pembayaran untuk menghindari denda.\n\nHubungi kami: {{collector_phone}}',
         '["name", "amount", "days_overdue", "collector_phone"]', 1),

    -- SMS Templates
        (4, 'Reminder H-Day SMS', 'sms', 'h_day', NULL,
         'Angsuran Anda Rp {{amount}} jatuh tempo hari ini. Bayar: {{payment_link}}',
         '["amount", "payment_link"]', 1),

    -- Email Templates
        (5, 'Reminder H-3 Email', 'email', 'h_minus_3', 'Pengingat Pembayaran Angsuran',
         '<html><body><p>Yth. {{name}},</p><p>Kami mengingatkan bahwa pembayaran angsuran Anda sebesar <strong>Rp {{amount}}</strong> akan jatuh tempo pada <strong>{{due_date}}</strong>.</p><p>Mohon lakukan pembayaran tepat waktu untuk menghindari denda.</p><p>Terima kasih.</p></body></html>',
         '["name", "amount", "due_date"]', 1);
END

SET IDENTITY_INSERT [dbo].[notification_templates] OFF;
GO

-- =============================================================================
-- INSERT SYSTEM CONFIGURATIONS
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM [dbo].[system_configurations])
BEGIN
    INSERT INTO [dbo].[system_configurations] ([config_key], [config_value], [description])
    VALUES
        ('LATE_FEE_PERCENTAGE', '0.05', 'Late fee percentage (5%)'),
        ('LATE_FEE_MAX_AMOUNT', '500000', 'Maximum late fee amount'),
        ('BUCKET_1_DAYS', '30', 'Bucket 1: 1-30 days past due'),
        ('BUCKET_2_DAYS', '60', 'Bucket 2: 31-60 days past due'),
        ('BUCKET_3_DAYS', '90', 'Bucket 3: 61-90 days past due'),
        ('ESCALATION_DAYS', '90', 'Days before escalation (90+)'),
        ('REMINDER_H_MINUS_3_ENABLED', '1', 'Enable H-3 reminder'),
        ('REMINDER_H_DAY_ENABLED', '1', 'Enable H-day reminder'),
        ('REMINDER_H_PLUS_3_ENABLED', '1', 'Enable H+3 reminder'),
        ('REMINDER_H_PLUS_7_ENABLED', '1', 'Enable H+7 reminder'),
        ('MAX_RETRY_NOTIFICATION', '3', 'Max retry count for failed notifications'),
        ('PAYMENT_LINK_BASE_URL', 'https://payment.company.com', 'Base URL for payment links');
END
GO

PRINT 'Seed data inserted successfully.';
GO
