using System.Net.Http.Headers;
using System.Net.Http.Json;
using Ecommerce.Application.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using MimeKit.Utils;

namespace Ecommerce.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;
    private static readonly HttpClient _httpClient = new();

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string htmlBody, byte[]? attachmentBytes = null, string? attachmentName = null)
    {
        var resendApiKey = _configuration["ResendSettings:ApiKey"];

        // 1. إذا كان مفتاح Resend موجوداً (في السحابة مثل Render)، استخدم HTTP API عبر منفذ 443
        if (!string.IsNullOrWhiteSpace(resendApiKey))
        {
            await SendViaResendApiAsync(resendApiKey, toEmail, subject, htmlBody, attachmentBytes, attachmentName);
            return;
        }

        // 2. محلياً (Development)، استمر في استخدام MailKit SMTP
        await SendViaSmtpAsync(toEmail, subject, htmlBody, attachmentBytes, attachmentName);
    }

    private async Task SendViaResendApiAsync(string apiKey, string toEmail, string subject, string htmlBody, byte[]? attachmentBytes, string? attachmentName)
    {
        var fromEmail = _configuration["ResendSettings:FromEmail"] ?? "E-Commerce Platform <onboarding@resend.dev>";

        var attachmentsList = new List<object>();
        if (attachmentBytes != null && !string.IsNullOrEmpty(attachmentName))
        {
            attachmentsList.Add(new
            {
                filename = attachmentName,
                content = Convert.ToBase64String(attachmentBytes)
            });
        }

        var payload = new
        {
            from = fromEmail,
            to = new[] { toEmail },
            subject = subject,
            html = htmlBody,
            attachments = attachmentsList.Count > 0 ? attachmentsList : null
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://resend.com");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());
        request.Content = JsonContent.Create(payload);

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            _logger.LogError("Resend API failed ({StatusCode}): {Error}", response.StatusCode, errorBody);
            throw new Exception($"فشل إرسال البريد عبر Resend API: {response.StatusCode}");
        }

        _logger.LogInformation("Email sent successfully via Resend API to {ToEmail}", toEmail);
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
            TextBody = "........." // يمكنك استبدالها حسب محتوى الاميل المرسل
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
