using Volo.Abp.Application.Services;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Resource;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Authorization;
using E.ABP.Framework.Rbac.Domain.Shared.Resources;

namespace E.ABP.Framework.Rbac.Application.Services.System;

public class RbacResourceDefinitionService : ApplicationService, IRbacResourceDefinitionService
{
    private readonly IRbacResourceDefinitionDescriptorProvider _descriptorProvider;

    public RbacResourceDefinitionService(IRbacResourceDefinitionDescriptorProvider descriptorProvider)
    {
        _descriptorProvider = descriptorProvider;
    }

    [Permission("system:menu:list")]
    public Task<List<RbacResourceGetListOutputDto>> GetListAsync()
    {
        var resources = _descriptorProvider.GetResources();
        var output = resources
            .OrderBy(x => x.ResourceCode, StringComparer.OrdinalIgnoreCase)
            .Select(x => new RbacResourceGetListOutputDto
            {
                ResourceCode = x.ResourceCode,
                DisplayName = x.DisplayName,
                Description = x.Description,
                Actions = x.Actions
                    .OrderBy(action => action.ActionCode, StringComparer.OrdinalIgnoreCase)
                    .Select(action => new RbacResourceActionGetListOutputDto
                    {
                        ActionCode = action.ActionCode,
                        DisplayName = action.DisplayName
                    })
                    .ToList()
            })
            .ToList();

        return Task.FromResult(output);
    }
}
