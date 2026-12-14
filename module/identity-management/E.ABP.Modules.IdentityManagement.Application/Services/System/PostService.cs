using SqlSugar;
using Volo.Abp.Application.Dtos;
using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Post;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Volo.Abp.ObjectMapping;

namespace E.ABP.Framework.Rbac.Application.Services.System
{
    /// <summary>
    /// Post服务实现
    /// </summary>
    public class PostService : EABPCrudAppService<SysPostAggregateRoot, PostGetOutputDto, PostGetListOutputDto, Guid,
            PostGetListInputVo, PostCreateInputVo, PostUpdateInputVo>,
        IPostService
    {
        private readonly ISqlSugarRepository<SysPostAggregateRoot, Guid> _repository;
        private readonly IObjectMapper _mapper;

        public PostService(ISqlSugarRepository<SysPostAggregateRoot, Guid> repository, IObjectMapper mapper) : base(repository)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public override async Task<PagedResultDto<PostGetListOutputDto>> GetListAsync(PostGetListInputVo input)
        {
            RefAsync<int> total = 0;

            var entities = await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                .WhereIF(!string.IsNullOrEmpty(input.PostName), x => x.PostName.Contains(input.PostName!))
                .WhereIF(input.State is not null, x => x.State == input.State)
                .OrderByDescending(x => x.OrderNum)
                .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);
            return new PagedResultDto<PostGetListOutputDto>(total, await MapToGetListOutputDtosAsync(entities));
        }

        protected override async Task CheckCreateInputDtoAsync(PostCreateInputVo input)
        {
            var isExist =
                await _repository.IsAnyAsync(x => x.PostCode == input.PostCode);
            if (isExist)
            {
                throw new UserFriendlyException(PostConst.Exist);
            }
        }

        protected override async Task CheckUpdateInputDtoAsync(SysPostAggregateRoot entity, PostUpdateInputVo input)
        {
            var isExist = await _repository._DbQueryable.Where(x => x.Id != entity.Id)
                .AnyAsync(x => x.PostCode == input.PostCode);
            if (isExist)
            {
                throw new UserFriendlyException(RoleConst.Exist);
            }
        }
        public async Task<List<OptionResponse<Guid>>> GetOptionsAsync()
        {
            List<OptionResponse<Guid>> dataResult = new List<OptionResponse<Guid>>();
            var entities = await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                .Where(x=>x.State==true)
                // .Where(x=>x.DictType== dicType)
                .OrderByDescending(x => x.OrderNum)
                .ToListAsync();
            // var list = await  _sysMenuRepository.AsQueryable()
            //         .OrderBy(o=>o.Id, OrderByType.Desc)
            //         .ToListAsync()
            //     ;
            var rootIds = entities.ToList();
            dataResult.AddRange(_mapper.Map<List<SysPostAggregateRoot>,List<OptionResponse<Guid>>>(rootIds));
            
            return dataResult;
        }
    }
}