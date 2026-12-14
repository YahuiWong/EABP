using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.SqlSugarCore.DataSeeds
{
    /// <summary>
    /// 组织单元数据迁移器。
    /// 将现有的 sys_dept 数据迁移到新的 sys_org_unit 表。
    /// </summary>
    public class OrgUnitDataMigrator : IDataSeedContributor, ITransientDependency
    {
        private readonly ISqlSugarRepository<SysDeptAggregateRoot> _deptRepository;
        private readonly ISqlSugarRepository<SysOrgUnitAggregateRoot> _orgUnitRepository;
        private readonly ISqlSugarRepository<SysUserAggregateRoot> _userRepository;
        private readonly ISqlSugarRepository<SysRoleDeptEntity> _roleDeptRepository;

        public OrgUnitDataMigrator(
            ISqlSugarRepository<SysDeptAggregateRoot> deptRepository,
            ISqlSugarRepository<SysOrgUnitAggregateRoot> orgUnitRepository,
            ISqlSugarRepository<SysUserAggregateRoot> userRepository,
            ISqlSugarRepository<SysRoleDeptEntity> roleDeptRepository)
        {
            _deptRepository = deptRepository;
            _orgUnitRepository = orgUnitRepository;
            _userRepository = userRepository;
            _roleDeptRepository = roleDeptRepository;
        }

        [UnitOfWork]
        public async Task SeedAsync(DataSeedContext context)
        {
            // 检查是否已经有 Org Unit 数据
            if (await _orgUnitRepository.IsAnyAsync(x => true))
            {
                return;
            }

            // 获取所有未删除的部门
            var depts = await _deptRepository._DbQueryable
                .Where(x => !x.IsDeleted)
                .ToListAsync();

            if (depts.Count == 0)
            {
                return;
            }

            // 创建部门到组织单元的映射
            var deptToOrgUnitMap = new Dictionary<Guid, Guid>();

            foreach (var dept in depts)
            {
                var orgUnitId = Guid.NewGuid();
                deptToOrgUnitMap[dept.Id] = orgUnitId;

                var orgUnit = new SysOrgUnitAggregateRoot(orgUnitId)
                {
                    OrgUnitName = dept.DeptName,
                    OrgUnitCode = dept.DeptCode,
                    Leader = dept.Leader,
                    ParentId = NormalizeParentId(dept.ParentId, deptToOrgUnitMap),
                    Remark = dept.Remark,
                    OrderNum = dept.OrderNum,
                    State = dept.State,
                    IsDeleted = false,
                    CreationTime = dept.CreationTime,
                    CreatorId = dept.CreatorId,
                    LastModificationTime = dept.LastModificationTime,
                    LastModifierId = dept.LastModifierId
                };

                await _orgUnitRepository.InsertAsync(orgUnit);
            }

            // 更新用户部门ID指向新的组织单元ID
            await UpdateUserDeptIdsAsync(deptToOrgUnitMap);

            // 更新角色部门关系指向新的组织单元ID
            await UpdateRoleDeptRelationsAsync(deptToOrgUnitMap);
        }

        private static Guid NormalizeParentId(Guid parentId, Dictionary<Guid, Guid> deptToOrgUnitMap)
        {
            if (parentId == Guid.Empty)
            {
                return Guid.Empty;
            }

            // 如果找到映射，使用新的 Org Unit ID，否则继续使用原来的 Dept ID（用于兼容）
            return deptToOrgUnitMap.TryGetValue(parentId, out var newId) ? newId : parentId;
        }

        private async Task UpdateUserDeptIdsAsync(Dictionary<Guid, Guid> deptToOrgUnitMap)
        {
            // 获取所有有部门的用户。
            // 注意：闭包捕获的字典方法调用（ContainsKey）SqlSugar 无法翻译成 SQL，
            // 因此只把可翻译的条件下推到数据库，字典过滤在内存中完成。
            var usersWithDept = await _userRepository._DbQueryable
                .Where(x => x.DeptId != null)
                .ToListAsync();

            var users = usersWithDept
                .Where(x => x.DeptId.HasValue && deptToOrgUnitMap.ContainsKey(x.DeptId.Value))
                .ToList();

            if (users.Count == 0)
            {
                return;
            }

            // 更新用户的 DeptId
            foreach (var user in users)
            {
                user.DeptId = deptToOrgUnitMap[user.DeptId.Value];
                user.LastModificationTime = DateTime.UtcNow;
            }

            await _userRepository.UpdateRangeAsync(users);
        }

        private async Task UpdateRoleDeptRelationsAsync(Dictionary<Guid, Guid> deptToOrgUnitMap)
        {
            // 获取所有角色部门关系。
            // 同上：字典过滤不能进 SQL 表达式，先取回再在内存中过滤。
            var allRoleDepts = await _roleDeptRepository._DbQueryable
                .ToListAsync();

            var roleDepts = allRoleDepts
                .Where(x => deptToOrgUnitMap.ContainsKey(x.DeptId))
                .ToList();

            if (roleDepts.Count == 0)
            {
                return;
            }

            // 更新角色部门关系的 DeptId
            foreach (var roleDept in roleDepts)
            {
                roleDept.DeptId = deptToOrgUnitMap[roleDept.DeptId];
            }

            await _roleDeptRepository.UpdateRangeAsync(roleDepts);
        }
    }
}
