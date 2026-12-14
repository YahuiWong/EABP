using System;
using System.Linq;
using System.Text;
using SqlSugar;
using Volo.Abp.Domain.Entities;

namespace E.ABP.Framework.Rbac.Domain.Entities
{
    ///<summary>
    ///角色和菜单关联表
    ///</summary>
    [SugarTable("sys_role_dept")]
    public partial class SysRoleDeptEntity: Entity<Guid>
    {
           public SysRoleDeptEntity(){


           }
           /// <summary>
           /// 主键
           /// </summary>
           [SugarColumn(IsPrimaryKey = true)]
           public override Guid Id { get; protected set; }
           /// <summary>
            /// Desc_New:角色ID
            /// Default_New:
            /// Nullable_New:False
            /// </summary>           
           [SugarColumn(ColumnName="role_id")]
           public Guid RoleId {get;set;}

           /// <summary>
            /// Desc_Ne w部门ID
            /// Default_New:
            /// Nullable_New:False
            /// </summary>           
           [SugarColumn(ColumnName="dept_id")]
           public Guid DeptId {get;set;}

    }
}
