using SqlSugar;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Config;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.Application.Services
{
    /// <summary>
    /// Config服务实现
    /// </summary>
    public class ConfigService : EABPCrudAppService<SysConfigAggregateRoot, ConfigGetOutputDto, ConfigGetListOutputDto, Guid,
            ConfigGetListInputVo, ConfigCreateInputVo, ConfigUpdateInputVo>,
        IConfigService
    {
        private ISqlSugarRepository<SysConfigAggregateRoot, Guid> _repository;

        public ConfigService(ISqlSugarRepository<SysConfigAggregateRoot, Guid> repository) : base(repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// 多查
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public override async Task<PagedResultDto<ConfigGetListOutputDto>> GetListAsync(ConfigGetListInputVo input)
        {
            RefAsync<int> total = 0;

            var entities = await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                .WhereIF(!string.IsNullOrEmpty(input.ConfigKey),
                    x => x.ConfigKey.Contains(input.ConfigKey!))
                .WhereIF(!string.IsNullOrEmpty(input.ConfigName), x => x.ConfigName!.Contains(input.ConfigName!))
                .WhereIF(input.StartTime is not null && input.EndTime is not null,
                    x => x.CreationTime >= input.StartTime && x.CreationTime <= input.EndTime)
                .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);
            return new PagedResultDto<ConfigGetListOutputDto>(total, await MapToGetListOutputDtosAsync(entities));
        }

        protected override async Task CheckCreateInputDtoAsync(ConfigCreateInputVo input)
        {
            var isExist =
                await _repository.IsAnyAsync(x => x.ConfigKey == input.ConfigKey);
            if (isExist)
            {
                throw new UserFriendlyException(ConfigConst.Exist);
            }
        }

        protected override async Task CheckUpdateInputDtoAsync(SysConfigAggregateRoot entity, ConfigUpdateInputVo input)
        {
            var isExist = await _repository._DbQueryable.Where(x => x.Id != entity.Id)
                .AnyAsync(x => x.ConfigKey == input.ConfigKey);
            if (isExist)
            {
                throw new UserFriendlyException(ConfigConst.Exist);
            }
        }
    }
}