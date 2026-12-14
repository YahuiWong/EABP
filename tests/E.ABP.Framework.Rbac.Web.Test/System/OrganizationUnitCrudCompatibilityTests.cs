using E.ABP.Framework.Rbac.Application.Contracts.Dtos.OrganizationUnit;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class OrganizationUnitCrudCompatibilityTests : EABPrameworkRbacTestWebBase
{
    private readonly IOrganizationUnitService _organizationUnitService;
    private readonly ISqlSugarRepository<SysOrgUnitAggregateRoot> _orgUnitRepository;

    public OrganizationUnitCrudCompatibilityTests()
    {
        _organizationUnitService = GetRequiredService<IOrganizationUnitService>();
        _orgUnitRepository = GetRequiredService<ISqlSugarRepository<SysOrgUnitAggregateRoot>>();
    }

    [Fact]
    public async Task OrganizationUnit_Delete_Should_Mark_SoftDeleted_And_Disappear_From_List()
    {
        var code = $"OrgUnit-{Guid.NewGuid():N}";
        var created = await _organizationUnitService.CreateAsync(new OrganizationUnitCreateInput
        {
            OrganizationUnitName = code,
            OrganizationUnitCode = code,
            ParentId = Guid.Empty,
            State = true
        });

        var beforeDelete = await _organizationUnitService.GetListAsync(new OrganizationUnitGetListInput
        {
            OrganizationUnitName = code,
            SkipCount = 0,
            MaxResultCount = 20
        });
        beforeDelete.Items.Any(x => x.Id == created.Id).ShouldBeTrue();

        await _organizationUnitService.DeleteAsync(new List<Guid> { created.Id });

        var deleted = await _orgUnitRepository._DbQueryable.FirstAsync(x => x.Id == created.Id);
        deleted.ShouldNotBeNull();
        deleted.IsDeleted.ShouldBeTrue();

        var afterDelete = await _organizationUnitService.GetListAsync(new OrganizationUnitGetListInput
        {
            OrganizationUnitName = code,
            SkipCount = 0,
            MaxResultCount = 20
        });
        afterDelete.Items.Any(x => x.Id == created.Id).ShouldBeFalse();
    }
}
