using E.ABP.Modules.EmailManagement.Domain.Models;
using Volo.Abp.Domain.Services;

namespace E.ABP.Modules.EmailManagement.Domain.Managers;

public interface IEmailSender : IDomainService
{
    Task SendAsync(SmtpEmailConfig config, EmailSendMessage message, CancellationToken cancellationToken = default);
}
