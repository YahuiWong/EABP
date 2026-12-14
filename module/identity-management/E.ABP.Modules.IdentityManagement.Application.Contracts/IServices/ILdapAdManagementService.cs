using E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Services;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices;

public interface ILdapAdManagementService : IApplicationService
{
    Task<LdapAdTestConnectionOutputDto> TestConnectionAsync([FromBody] LdapAdTestConnectionInput input);

    Task<IReadOnlyList<LdapAdSearchUserOutputDto>> SearchUsersAsync([FromBody] LdapAdSearchUsersInput input);
}
