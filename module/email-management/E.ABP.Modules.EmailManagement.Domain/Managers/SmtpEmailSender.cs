using System.Net;
using System.Net.Mail;
using E.ABP.Modules.EmailManagement.Domain.Models;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Services;

namespace E.ABP.Modules.EmailManagement.Domain.Managers;

public class SmtpEmailSender : DomainService, IEmailSender, ITransientDependency
{
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(ILogger<SmtpEmailSender> logger)
    {
        _logger = logger;
    }

    public async Task SendAsync(SmtpEmailConfig config, EmailSendMessage message, CancellationToken cancellationToken = default)
    {
        using var smtpClient = new SmtpClient(config.Host, config.Port)
        {
            EnableSsl = config.EnableSsl,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(config.UserName, config.Password)
        };

        using var mailMessage = new MailMessage
        {
            From = new MailAddress(config.FromAddress, config.FromName),
            Subject = message.Subject,
            Body = message.Body,
            IsBodyHtml = message.IsHtml
        };

        mailMessage.To.Add(message.To);

        try
        {
            await smtpClient.SendMailAsync(mailMessage, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Email send failed. To={To}, Subject={Subject}", message.To, message.Subject);
            throw;
        }
    }
}
