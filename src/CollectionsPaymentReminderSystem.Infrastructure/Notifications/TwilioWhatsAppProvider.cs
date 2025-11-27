using CollectionsPaymentReminderSystem.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace CollectionsPaymentReminderSystem.Infrastructure.Notifications;

public class TwilioWhatsAppProvider : INotificationProvider
{
    private readonly ILogger<TwilioWhatsAppProvider> _logger;
    private readonly string _accountSid;
    private readonly string _authToken;
    private readonly string _fromNumber;

    public string Channel => "whatsapp";

    public TwilioWhatsAppProvider(ILogger<TwilioWhatsAppProvider> logger)
    {
        _logger = logger;
        _accountSid = Environment.GetEnvironmentVariable("TWILIO_ACCOUNT_SID") ?? "";
        _authToken = Environment.GetEnvironmentVariable("TWILIO_AUTH_TOKEN") ?? "";
        _fromNumber = Environment.GetEnvironmentVariable("TWILIO_WHATSAPP_FROM") ?? "whatsapp:+14155238886";

        if (!string.IsNullOrEmpty(_accountSid) && !string.IsNullOrEmpty(_authToken))
        {
            TwilioClient.Init(_accountSid, _authToken);
        }
    }

    public async Task<(bool Success, string? MessageId, string? Error)> SendMessageAsync(
        string recipient,
        string message,
        string? subject = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrEmpty(_accountSid) || string.IsNullOrEmpty(_authToken))
            {
                _logger.LogWarning("Twilio credentials not configured. Skipping WhatsApp send.");
                return (false, null, "Twilio not configured");
            }

            // Format WhatsApp number
            var toNumber = recipient.StartsWith("whatsapp:") ? recipient : $"whatsapp:{recipient}";

            var messageResource = await MessageResource.CreateAsync(
                body: message,
                from: new PhoneNumber(_fromNumber),
                to: new PhoneNumber(toNumber)
            );

            _logger.LogInformation("WhatsApp message sent successfully. SID: {MessageSid}, Status: {Status}",
                messageResource.Sid, messageResource.Status);

            return (true, messageResource.Sid, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send WhatsApp to {Recipient}", recipient);
            return (false, null, ex.Message);
        }
    }
}
