using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Qubriq.Application.Delivery.Interfaces;

namespace Qubriq.Infrastructure.Delivery;

public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default)
    {
        var host = Environment.GetEnvironmentVariable("SMTP_HOST") ?? _config["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogInformation("SMTP_HOST is not configured; skipping email to {Email} ({Subject}).", toEmail, subject);
            return;
        }

        var portStr = Environment.GetEnvironmentVariable("SMTP_PORT") ?? _config["Smtp:Port"] ?? "587";
        var port = int.TryParse(portStr, out var p) ? p : 587;
        var user = Environment.GetEnvironmentVariable("SMTP_USERNAME") ?? _config["Smtp:Username"];
        var pass = Environment.GetEnvironmentVariable("SMTP_PASSWORD") ?? _config["Smtp:Password"];
        var from = Environment.GetEnvironmentVariable("SMTP_FROM_EMAIL") ?? _config["Smtp:FromEmail"] ?? "noreply@qubriq.local";
        var sslStr = Environment.GetEnvironmentVariable("SMTP_ENABLE_SSL") ?? _config["Smtp:EnableSsl"] ?? "true";
        var enableSsl = !bool.TryParse(sslStr, out var ssl) || ssl;

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            Credentials = !string.IsNullOrWhiteSpace(user) ? new NetworkCredential(user, pass) : CredentialCache.DefaultNetworkCredentials
        };

        using var msg = new MailMessage(from, toEmail, subject, body);
        await client.SendMailAsync(msg, ct);
    }
}
