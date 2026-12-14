using E.ABP.Framework.Rbac.Application.Contracts.Dtos.ClaimType;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class ClaimTypeCrudCompatibilityTests : EABPrameworkRbacTestWebBase
{
    private readonly IClaimTypeService _claimTypeService;
    private readonly ISqlSugarRepository<DictionaryEntity, Guid> _dictionaryRepository;
    private readonly ISqlSugarRepository<DictionaryTypeAggregateRoot, Guid> _dictionaryTypeRepository;

    public ClaimTypeCrudCompatibilityTests()
    {
        _claimTypeService = GetRequiredService<IClaimTypeService>();
        _dictionaryRepository = GetRequiredService<ISqlSugarRepository<DictionaryEntity, Guid>>();
        _dictionaryTypeRepository = GetRequiredService<ISqlSugarRepository<DictionaryTypeAggregateRoot, Guid>>();
    }

    [Fact]
    public async Task ClaimType_Create_Update_Delete_Should_Stay_On_Stable_Dictionary_Surface()
    {
        var unique = $"claim-{Guid.NewGuid():N}";

        var created = await _claimTypeService.CreateAsync(new ClaimTypeCreateInput
        {
            ClaimType = unique,
            DisplayName = "租户编号",
            Description = "first batch",
            IsRequired = true,
            State = true,
            OrderNum = 1
        });

        created.ClaimType.ShouldBe(unique);
        created.DisplayName.ShouldBe("租户编号");
        created.IsRequired.ShouldBeTrue();

        var container = await _dictionaryTypeRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .FirstAsync(x => x.DictType == ClaimTypeConst.ContainerCode);
        container.ShouldNotBeNull();
        container.DictName.ShouldBe(ClaimTypeConst.ContainerName);

        var stored = await _dictionaryRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .FirstAsync(x => x.Id == created.Id);
        stored.ShouldNotBeNull();
        stored.DictType.ShouldBe(ClaimTypeConst.ContainerCode);
        stored.DictValue.ShouldBe(unique);

        var listed = await _claimTypeService.GetListAsync(new ClaimTypeGetListInput
        {
            Keyword = unique,
            SkipCount = 0,
            MaxResultCount = 20
        });
        listed.Items.Any(x => x.Id == created.Id).ShouldBeTrue();

        var updated = await _claimTypeService.UpdateAsync(created.Id, new ClaimTypeUpdateInput
        {
            ClaimType = $"{unique}_updated",
            DisplayName = "租户编号-更新",
            Description = "updated",
            IsRequired = false,
            State = true,
            OrderNum = 2
        });
        updated.ClaimType.ShouldBe($"{unique}_updated");
        updated.IsRequired.ShouldBeFalse();

        await _claimTypeService.DeleteAsync(created.Id.ToString());

        var deleted = await _dictionaryRepository._DbQueryable.FirstAsync(x => x.Id == created.Id);
        deleted.ShouldNotBeNull();
        deleted.IsDeleted.ShouldBeTrue();

        var afterDelete = await _claimTypeService.GetListAsync(new ClaimTypeGetListInput
        {
            Keyword = unique,
            SkipCount = 0,
            MaxResultCount = 20
        });
        afterDelete.Items.Any(x => x.Id == created.Id).ShouldBeFalse();
    }
}
