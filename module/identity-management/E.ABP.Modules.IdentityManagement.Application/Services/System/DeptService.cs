using SqlSugar;
using Volo.Abp.Application.Dtos;
using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Dept;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Repositories;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using Volo.Abp.ObjectMapping;

namespace E.ABP.Framework.Rbac.Application.Services.System
{
    /// <summary>
    /// Dept服务实现
    /// </summary>
    public class DeptService : EABPCrudAppService<SysDeptAggregateRoot, DeptGetOutputDto, DeptGetListOutputDto, Guid,
        DeptGetListInputVo, DeptCreateInputVo, DeptUpdateInputVo>, IDeptService
    {
        private IDeptRepository _repository;
        private readonly IObjectMapper _mapper;

        public DeptService(IDeptRepository repository, IObjectMapper mapper) : base(repository)
        {
            _repository = repository;
            _mapper = mapper;
        }

        [RemoteService(false)]
        public async Task<List<Guid>> GetChildListAsync(Guid deptId)
        {
            return await _repository.GetChildListAsync(deptId);
        }

        /// <summary>
        /// 通过角色id查询该角色全部部门
        /// </summary>
        /// <returns></returns>
        //[Route("{roleId}")]
        public async Task<List<DeptGetListOutputDto>> GetRoleIdAsync(Guid roleId)
        {
            var entities = await _repository.GetListRoleIdAsync(roleId);
            return await MapToGetListOutputDtosAsync(entities);
        }

        /// <summary>
        /// 多查
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public override async Task<PagedResultDto<DeptGetListOutputDto>> GetListAsync(DeptGetListInputVo input)
        {
            RefAsync<int> total = 0;
            var entities = await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                .WhereIF(!string.IsNullOrEmpty(input.DeptName), u => u.DeptName.Contains(input.DeptName!))
                .WhereIF(input.State is not null, u => u.State == input.State)
                .OrderBy(u => u.OrderNum, OrderByType.Asc)
                .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);
            return new PagedResultDto<DeptGetListOutputDto>
            {
                Items = await MapToGetListOutputDtosAsync(entities),
                TotalCount = total
            };
        }
       
        protected override async Task CheckCreateInputDtoAsync(DeptCreateInputVo input)
        {
            var isExist =
                await _repository.IsAnyAsync(x => x.DeptCode == input.DeptCode);
            if (isExist)
            {
                throw new UserFriendlyException(DeptConst.Exist);
            }
        }

        protected override async Task CheckUpdateInputDtoAsync(SysDeptAggregateRoot entity, DeptUpdateInputVo input)
        {
            var isExist = await _repository._DbQueryable.Where(x => x.Id != entity.Id)
                .AnyAsync(x => x.DeptCode == input.DeptCode);
            if (isExist)
            {
                throw new UserFriendlyException(DeptConst.Exist);
            }
        }
        
         /// <summary>
        /// 多查
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<List<DeptGetItemOutputDto>> GetAllListAsync(DeptGetListInputVo input)
        {
            List<DeptGetItemOutputDto> dataResult = new List<DeptGetItemOutputDto>();
            var list =  await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                .OrderBy(x=>x.OrderNum)
                .ToTreeAsync(m=>m.Children,m=>m.ParentId,Guid.Empty)
                ;
            // var rootIds = list.Where(d => d.ParentId == Guid.Empty).ToList();
            // dataResult.AddRange(_mapper.Map<List<SysDeptAggregateRoot>,List<DeptGetItemOutputDto>>(rootIds));
            // foreach (var rootDataResult in dataResult)
            // {
            //     rootDataResult.Children.AddRange(recurDeptList(rootDataResult.Id, list));   
            // }

            dataResult = _mapper.Map<List<SysDeptAggregateRoot>, List<DeptGetItemOutputDto>>(list);
            return dataResult;
        }
        // /**
        //         * 递归生成部门树形列表
        //         *
        //         * @param parentId
        //         * @param deptList
        //         * @return
        //         */
        // private List<DeptGetItemOutputDto> recurDeptList(Guid parentId, List<SysDeptAggregateRoot> deptList)
        // {
        //     var childs = deptList.Where(d => d.ParentId == parentId).ToList();
        //     var chidlResponse = _mapper.Map<List<SysDeptAggregateRoot>,List<DeptGetItemOutputDto>>(childs);
        //     foreach (var items in chidlResponse)
        //     {
        //         items.Children.AddRange(recurDeptList(items.Id, deptList));
        //     }
        //     return chidlResponse;
        // }
        public async Task<List<OptionResponse<Guid>>> GetOptionsAsync()
        {
            List<OptionResponse<Guid>> dataResult = new List<OptionResponse<Guid>>();
            var entities = await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                // .Where(x=>x.State==true)
                .OrderByDescending(x => x.OrderNum)
                .ToTreeAsync(m=>m.Children,m=>m.ParentId,Guid.Empty);
            // var list = await  _sysMenuRepository.AsQueryable()
            //         .OrderBy(o=>o.Id, OrderByType.Desc)
            //         .ToListAsync()
            //     ;
            // var rootIds = entities.Where(d => d.ParentId==Guid.Empty).ToList();
            // dataResult.AddRange(_mapper.Map<List<SysDeptAggregateRoot>,List<OptionResponse<Guid>>>(rootIds));
            // foreach (var rootDataResult in dataResult)
            // {
            //     rootDataResult.children.AddRange(recurMenuOptionList(rootDataResult.value, entities));   
            // }
            dataResult= _mapper.Map<List<SysDeptAggregateRoot>, List<OptionResponse<Guid>>>(entities);
            return dataResult;
        }
        // /// <summary>
        // /// 递归生成部门表格层级列表
        // /// </summary>
        // /// <param name="parentId"></param>
        // /// <param name="deptList"></param>
        // /// <returns></returns>
        // private List<OptionResponse<Guid>> recurMenuOptionList(Guid parentId, List<SysDeptAggregateRoot> deptList)
        // {
        //     var childs = deptList.Where(d => d.ParentId == parentId).ToList();
        //     var chidlResponse = _mapper.Map<List<SysDeptAggregateRoot>,List<OptionResponse<Guid>>>(childs);
        //     foreach (var items in chidlResponse)
        //     {
        //         items.children.AddRange(recurMenuOptionList(items.value, deptList));
        //     }
        //     return chidlResponse;
        // }
    }
}
