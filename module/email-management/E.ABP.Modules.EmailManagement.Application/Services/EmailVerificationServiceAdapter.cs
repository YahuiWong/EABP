using E.ABP.Framework.Email.Verification.Dtos;
using E.ABP.Framework.Email.Verification.Services;
using E.ABP.Modules.EmailManagement.Application.Contracts.IServices;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.EmailManagement.Application.Services;

public class EmailVerificationServiceAdapter : IEmailVerificationService, ITransientDependency
{
    private readonly IEmailManagementService _emailManagementService;

    public EmailVerificationServiceAdapter(IEmailManagementService emailManagementService)
    {
        _emailManagementService = emailManagementService;
    }

    public async Task<EmailVerificationSendOutput> SendVerificationCodeAsync(EmailVerificationSendInput input)
    {
        var output = await _emailManagementService.SendVerificationCodeAsync(new Contracts.Dtos.EmailVerificationSendInput
        {
            Email = input.Email,
            Purpose = input.Purpose
        });

        return new EmailVerificationSendOutput
        {
            Email = output.Email,
            Purpose = output.Purpose,
            SentAt = output.SentAt,
            ExpiresInSeconds = output.ExpiresInSeconds,
            DebugCode = output.DebugCode
        };
    }
}
