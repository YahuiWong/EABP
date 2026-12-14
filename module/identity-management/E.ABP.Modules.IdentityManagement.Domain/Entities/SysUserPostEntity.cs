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
    [SugarTable("sys_user_post")]
    public partial class SysUserPostEntity: Entity<Guid>
    {
           public SysUserPostEntity(){


           }
           /// <summary>
           /// 主键
           /// </summary>
           [SugarColumn(IsPrimaryKey = true)]
           public override Guid Id { get; protected set; }

           /// <summary>
           /// 用户id
           /// </summary>      
           [SugarColumn(IsPrimaryKey=true,ColumnName="user_id")]
           public Guid UserId {get;set;}

           /// <summary>
           /// 岗位id 
           ///</summary>       
           [SugarColumn(IsPrimaryKey=true,ColumnName="post_id")]
           public Guid PostId {get;set;}

    }
}
