using Volo.Abp.Application.Dtos;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices;

public interface IAuthService
{
    Task<AuthOutputDto?> TryGetAuthInfoAsync(string? openId, string authType, Guid? userId = null);
    Task<AuthOutputDto> CreateAsync(AuthCreateOrUpdateInputDto input);
}