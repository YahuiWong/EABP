using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.ClaimType;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Dictionary;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.DictionaryType;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.Application.Services.System;

public class ClaimTypeService : ApplicationService, IClaimTypeService
{
    private readonly IDictionaryService _dictionaryService;
    private readonly IDictionaryTypeService _dictionaryTypeService;
    private readonly ISqlSugarRepository<DictionaryEntity, Guid> _dictionaryRepository;
    private readonly ISqlSugarRepository<DictionaryTypeAggregateRoot, Guid> _dictionaryTypeRepository;

    public ClaimTypeService(
        IDictionaryService dictionaryService,
        IDictionaryTypeService dictionaryTypeService,
        ISqlSugarRepository<DictionaryEntity, Guid> dictionaryRepository,
        ISqlSugarRepository<DictionaryTypeAggregateRoot, Guid> dictionaryTypeRepository)
    {
        _dictionaryService = dictionaryService;
        _dictionaryTypeService = dictionaryTypeService;
        _dictionaryRepository = dictionaryRepository;
        _dictionaryTypeRepository = dictionaryTypeRepository;
    }

    public async Task<PagedResultDto<ClaimTypeGetListOutputDto>> GetListAsync([FromQuery] ClaimTypeGetListInput input)
    {
        await EnsureContainerAsync();

        RefAsync<int> total = 0;
        var query = _dictionaryRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .Where(x => x.DictType == ClaimTypeConst.ContainerCode)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword),
                x => x.DictValue.Contains(input.Keyword!) || (x.DictLabel != null && x.DictLabel.Contains(input.Keyword!)))
            .WhereIF(input.State.HasValue, x => x.State == input.State!.Value)
            .OrderByDescending(x => x.OrderNum);

        var entities = await query.ToPageListAsync(input.SkipCount, input.MaxResultCount, total);

        return new PagedResultDto<ClaimTypeGetListOutputDto>(
            total,
            entities.Select(MapToGetListOutput).ToList());
    }

    public async Task<ClaimTypeGetOutputDto> GetAsync([FromRoute] Guid id)
    {
        await EnsureContainerAsync();

        var entity = await _dictionaryRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .Where(x => x.DictType == ClaimTypeConst.ContainerCode)
            .FirstAsync(x => x.Id == id);

        if (entity == null)
        {
            throw new UserFriendlyException("声明类型不存在");
        }

        return MapToGetOutput(entity);
    }

    public async Task<ClaimTypeGetOutputDto> CreateAsync([FromBody] ClaimTypeCreateInput input)
    {
        await EnsureContainerAsync();
        await EnsureClaimTypeUniqueAsync(input.ClaimType);

        var created = await _dictionaryService.CreateAsync(new DictionaryCreateInputVo
        {
            DictType = ClaimTypeConst.ContainerCode,
            DictValue = input.ClaimType.Trim(),
            DictLabel = input.DisplayName.Trim(),
            Remark = input.Description?.Trim(),
            IsDefault = input.IsRequired,
            State = input.State,
            OrderNum = input.OrderNum
        });

        return await GetAsync(created.Id);
    }

    public async Task<ClaimTypeGetOutputDto> UpdateAsync([FromRoute] Guid id, [FromBody] ClaimTypeUpdateInput input)
    {
        await EnsureContainerAsync();
        await EnsureClaimTypeUniqueAsync(input.ClaimType, id);

        var existing = await GetAsync(id);

        await _dictionaryService.UpdateAsync(id, new DictionaryUpdateInputVo
        {
            DictType = ClaimTypeConst.ContainerCode,
            DictValue = input.ClaimType.Trim(),
            DictLabel = input.DisplayName.Trim(),
            Remark = input.Description?.Trim(),
            IsDefault = input.IsRequired,
            State = input.State,
            OrderNum = input.OrderNum
        });

        return await GetAsync(existing.Id);
    }

    public Task DeleteAsync([FromQuery] string ids)
    {
        var targetIds = ids
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Guid.Parse)
            .ToList();
        return _dictionaryService.DeleteAsync(targetIds);
    }

    private async Task EnsureContainerAsync()
    {
        var exists = await _dictionaryTypeRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .AnyAsync(x => x.DictType == ClaimTypeConst.ContainerCode);

        if (exists)
        {
            return;
        }

        await _dictionaryTypeService.CreateAsync(new DictionaryTypeCreateInputVo
        {
            DictName = ClaimTypeConst.ContainerName,
            DictType = ClaimTypeConst.ContainerCode,
            Remark = "Claim Type first-batch semantic container",
            State = true
        });
    }

    private async Task EnsureClaimTypeUniqueAsync(string claimType, Guid? excludeId = null)
    {
        var normalizedClaimType = claimType.Trim();
        var exists = await _dictionaryRepository._DbQueryable
            .Where(x => !x.IsDeleted)
            .Where(x => x.DictType == ClaimTypeConst.ContainerCode)
            .WhereIF(excludeId.HasValue, x => x.Id != excludeId.Value)
            .AnyAsync(x => x.DictValue == normalizedClaimType);

        if (exists)
        {
            throw new UserFriendlyException(ClaimTypeConst.Exist);
        }
    }

    private static ClaimTypeGetListOutputDto MapToGetListOutput(DictionaryEntity entity)
    {
        return new ClaimTypeGetListOutputDto
        {
            Id = entity.Id,
            ClaimType = entity.DictValue,
            DisplayName = entity.DictLabel ?? string.Empty,
            Description = entity.Remark,
            IsRequired = entity.IsDefault,
            State = entity.State,
            OrderNum = entity.OrderNum,
            CreationTime = entity.CreationTime,
            CreatorId = entity.CreatorId
        };
    }

    private static ClaimTypeGetOutputDto MapToGetOutput(DictionaryEntity entity)
    {
        return new ClaimTypeGetOutputDto
        {
            Id = entity.Id,
            ClaimType = entity.DictValue,
            DisplayName = entity.DictLabel ?? string.Empty,
            Description = entity.Remark,
            IsRequired = entity.IsDefault,
            State = entity.State,
            OrderNum = entity.OrderNum,
            CreationTime = entity.CreationTime,
            CreatorId = entity.CreatorId
        };
    }
}
