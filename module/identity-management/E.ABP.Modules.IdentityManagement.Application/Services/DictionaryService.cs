using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Dictionary;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Volo.Abp.ObjectMapping;


namespace E.ABP.Framework.Rbac.Application.Services
{
    /// <summary>
    /// Dictionary服务实现
    /// </summary>
    public class DictionaryService : EABPCrudAppService<DictionaryEntity, DictionaryGetOutputDto, DictionaryGetListOutputDto, Guid, DictionaryGetListInputVo, DictionaryCreateInputVo, DictionaryUpdateInputVo>,
       IDictionaryService
    {
        private ISqlSugarRepository<DictionaryEntity, Guid> _repository;
        private readonly IObjectMapper _mapper;
        public DictionaryService(ISqlSugarRepository<DictionaryEntity, Guid> repository, IObjectMapper mapper) : base(repository)
        {
            _repository= repository;
            _mapper = mapper;
        }

        /// <summary>
        /// 查询
        /// </summary>

        public override async Task<PagedResultDto<DictionaryGetListOutputDto>> GetListAsync(DictionaryGetListInputVo input)
        {
            RefAsync<int> total = 0;
            var entities = await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                .WhereIF(input.DictType is not null, x => x.DictType == input.DictType)
                .WhereIF(input.DictLabel is not null, x => x.DictLabel!.Contains(input.DictLabel!))
                .WhereIF(input.DictValue is not null, x => x.DictValue!.Contains(input.DictValue!))
                .WhereIF(input.State is not null, x => x.State == input.State)
                .OrderByDescending(x => x.OrderNum)
                .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);
            return new PagedResultDto<DictionaryGetListOutputDto>
            {
                TotalCount = total,
                Items = await MapToGetListOutputDtosAsync(entities)
            };
        }


        /// <summary>
        /// 根据字典类型获取字典列表
        /// </summary>
        /// <param name="dicType"></param>
        /// <returns></returns>
        [Route("dictionary/dic-type/{dicType}")]
        public async Task<List<DictionaryGetListOutputDto>> GetDicType([FromRoute] string dicType)
        {
            var entities = await _repository.GetListAsync(u => u.DictType == dicType && u.State == true && !u.IsDeleted);
            var result = await MapToGetListOutputDtosAsync(entities);
            return result;
        }
        [Route("dictionary/options/{dicType}")]
        public async Task<List<OptionResponse<string>>> GetOptionsAsync([FromRoute] string dicType)
        {
            List<OptionResponse<string>> dataResult = new List<OptionResponse<string>>();
            var entities = await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                .Where(x=>x.State==true)
                .Where(x=>x.DictType== dicType)
                .OrderByDescending(x => x.OrderNum)
                .ToListAsync();
            // var list = await  _sysMenuRepository.AsQueryable()
            //         .OrderBy(o=>o.Id, OrderByType.Desc)
            //         .ToListAsync()
            //     ;
            var rootIds = entities.ToList();
            dataResult.AddRange(_mapper.Map<List<DictionaryEntity>,List<OptionResponse<string>>>(rootIds));
            
            return dataResult;
        }
    }
}
