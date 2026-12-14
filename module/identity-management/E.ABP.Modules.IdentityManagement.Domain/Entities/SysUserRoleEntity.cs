using System;
using System.Linq;
using System.Text;
using SqlSugar;
using Volo.Abp.Domain.Entities;

namespace E.ABP.Framework.Rbac.Domain.Entities
{
    ///<summary>
    ///用户和角色关联表
    ///</summary>
    [SugarTable("sys_user_role")]
    [Tenant("DBAdmin")]
    public partial class SysUserRoleEntity: Entity<Guid>
    {
           public SysUserRoleEntity(){


           }
           /// <summary>
           /// 主键
           /// </summary>
           [SugarColumn(IsPrimaryKey = true)]
           public override Guid Id { get; protected set; }

           /// <summary>
            /// Desc_New:用户ID
            /// Default_New:
            /// Nullable_New:False
            /// </summary>           
           [SugarColumn(IsPrimaryKey=true,ColumnName="user_id")]
           public Guid UserId {get;set;}

           /// <summary>
            /// Desc_New:角色ID
            /// Default_New:
            /// Nullable_New:False
            /// </summary>           
           [SugarColumn(IsPrimaryKey=true,ColumnName="role_id")]
           public Guid RoleId {get;set;}

    }
}
