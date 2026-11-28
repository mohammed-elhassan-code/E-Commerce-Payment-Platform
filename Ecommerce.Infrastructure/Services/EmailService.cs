using Ecommerce.Application.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using MimeKit.Utils;
using Resend;

namespace Ecommerce.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string htmlBody, byte[]? attachmentBytes = null, string? attachmentName = null)
    {/*
        var resendApiKey = _configuration["ResendSettings:ApiKey"];

        // 1. في السحابة (Render): استخدام حزمة Resend الرسمية عبر HTTPS
        if (!string.IsNullOrWhiteSpace(resendApiKey))
        {
            await SendViaResendSdkAsync(resendApiKey.Trim(), toEmail, subject, htmlBody, attachmentBytes, attachmentName);
            return;
        }

        // 2. محلياً (Development): استخدام MailKit SMTP
        await SendViaSmtpAsync(toEmail, subject, htmlBody, attachmentBytes, attachmentName);
    }

    private async Task SendViaResendSdkAsync(string apiKey, string toEmail, string subject, string htmlBody, byte[]? attachmentBytes, string? attachmentName)
    {
        IResend resend = ResendClient.Create(apiKey);

        var fromEmail = _configuration["ResendSettings:FromEmail"] ?? "onboarding@resend.dev";

        var message = new EmailMessage
        {
            From = fromEmail,
            To = toEmail,
            Subject = subject,
            HtmlBody = htmlBody
        };

        // إضافة فاتورة الـ PDF كمرفق إذا وُجدت
        if (attachmentBytes != null && !string.IsNullOrEmpty(attachmentName))
        {
            message.Attachments = new List<EmailAttachment>
            {
                new EmailAttachment
                {
                    Filename = attachmentName,
                    Content = attachmentBytes
                }
            };
        }

        var response = await resend.EmailSendAsync(message);
        _logger.LogInformation("Email sent successfully via Resend SDK to {ToEmail}. Message ID: {MessageId}", toEmail, response.Content);
        */

        var resendApiKey = _configuration["ResendSettings:ApiKey"];

        IResend resend = ResendClient.Create( resendApiKey );

var resp = await resend.EmailSendAsync( new EmailMessage()
{
    From = "onboarding@resend.dev",
    To = "mohammedelhassan2023@gmail.com",
    Subject = "Hello World",
    HtmlBody = "<p>test test test</p>",
} );


    }

    private async Task SendViaSmtpAsync(string toEmail, string subject, string htmlBody, byte[]? attachmentBytes, string? attachmentName)
    {
        var email = new MimeMessage();
        var senderName = _configuration["EmailSettings:SenderName"] ?? "E-Commerce Platform";
        var senderEmail = _configuration["EmailSettings:SenderEmail"]!;

        email.From.Add(new MailboxAddress(senderName, senderEmail));
        email.To.Add(MailboxAddress.Parse(toEmail));
        email.Subject = subject;
        email.MessageId = MimeUtils.GenerateMessageId();
        email.Date = DateTimeOffset.UtcNow;

        var builder = new BodyBuilder
        {
            HtmlBody = htmlBody,
            TextBody = ".................." // استبدلها بالنص المناسب لموضوع الاميل
        };

        if (attachmentBytes != null && !string.IsNullOrEmpty(attachmentName))
        {
            builder.Attachments.Add(attachmentName, attachmentBytes, new ContentType("application", "pdf"));
        }

        email.Body = builder.ToMessageBody();

        using var smtp = new SmtpClient();
        var smtpServer = _configuration["EmailSettings:SmtpServer"] ?? "smtp.gmail.com";
        var port = int.Parse(_configuration["EmailSettings:Port"] ?? "587");
        var password = _configuration["EmailSettings:Password"];

        await smtp.ConnectAsync(smtpServer.Trim(), port, SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(senderEmail, password);
        await smtp.SendAsync(new SendRequest(email));
        await smtp.DisconnectAsync(true);
    }
}
