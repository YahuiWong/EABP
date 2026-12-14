using E.ABP.Modules.EmailManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.EmailManagement.Application.Contracts.IServices;

public interface IEmailManagementService : IApplicationService, IRemoteService
{
    Task<TenantEmailSettingStatusDto> EnsureTenantSettingsAsync(Guid? tenantId = null);

    Task<TenantEmailSettingStatusDto> GetTenantSettingStatusAsync(Guid? tenantId = null);

    Task<EmailVerificationSendOutputDto> SendVerificationCodeAsync(EmailVerificationSendInput input);

    Task<bool> ValidateVerificationCodeAsync(EmailVerificationValidateInput input);
}
