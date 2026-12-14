using System;
using System.Linq;
using System.Text;
using E.ABP.Framework.Core.Data;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using SqlSugar;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;

namespace E.ABP.Framework.Rbac.Domain.Entities
{
    ///<summary>
    ///角色表
    ///</summary>
    [SugarTable("sys_role")]
    public partial class SysRoleAggregateRoot : AggregateRoot<Guid>, ISoftDelete, IAuditedObject, IOrderNum, IState
    {
           public SysRoleAggregateRoot(){


           }
           /// <summary>
            /// Desc_New:
            /// Default_New:
            /// Nullable_New:False
            /// </summary>           
           [SugarColumn(IsPrimaryKey=true,ColumnName="id")]
           public override Guid Id { get; protected set; }

         
           /// <summary>
           /// 逻辑删除
           /// </summary>
           public bool IsDeleted { get; set; }

           /// <summary>
           /// 创建时间
           /// </summary>
           public DateTime CreationTime { get; set; } = DateTime.Now;

           /// <summary>
           /// 创建者
           /// </summary>
           public Guid? CreatorId { get; set; }

           /// <summary>
           /// 最后修改者
           /// </summary>
           public Guid? LastModifierId { get; set; }

           /// <summary>
           /// 最后修改时间
           /// </summary>
           public DateTime? LastModificationTime { get; set; }

           /// <summary>
           /// 排序
           /// </summary>
           public int OrderNum { get; set; } = 0;


           /// <summary>
           /// 角色名
           /// </summary>
           public string RoleName { get; set; } = string.Empty;

           /// <summary>
           /// 角色编码 
           ///</summary>
           [SugarColumn(ColumnName = "RoleCode")]
           public string RoleCode { get; set; } = string.Empty;

           /// <summary>
           /// 描述 
           ///</summary>
           [SugarColumn(ColumnName = "Remark")]
           public string? Remark { get; set; }
           /// <summary>
           /// 角色数据范围 
           ///</summary>
           [SugarColumn(ColumnName = "DataScope")]
           public DataScopeEnum DataScope { get; set; } = DataScopeEnum.ALL;

           /// <summary>
           /// 状态
           /// </summary>
           public bool State { get; set; } = true;


           [Navigate(typeof(SysRoleMenuEntity), nameof(SysRoleMenuEntity.RoleId), nameof(SysRoleMenuEntity.MenuId))]
           public List<SysMenuAggregateRoot>? Menus { get; set; }

           [Navigate(typeof(SysRoleDeptEntity), nameof(SysRoleDeptEntity.RoleId), nameof(SysRoleDeptEntity.DeptId))]
           public List<SysRoleDeptEntity>? Depts { get; set; }
    }
}
