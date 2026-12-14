using System;
using System.Linq;
using System.Text;
using E.ABP.Framework.Core.Data;
using SqlSugar;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;

namespace E.ABP.Framework.Rbac.Domain.Entities
{
    ///<summary>
    ///岗位表
    ///</summary>
    [SugarTable("sys_post")]
    public partial class SysPostAggregateRoot: AggregateRoot<Guid>, ISoftDelete, IAuditedObject, IOrderNum, IState
    {
           public SysPostAggregateRoot(){


           }
           /// <summary>
           /// 主键
           /// </summary>
           [SugarColumn(IsPrimaryKey = true)]
           public override Guid Id { get; protected set; }

           /// <summary>
           /// 岗位编码 
           ///</summary>
           [SugarColumn(ColumnName = "PostCode")]
           public string PostCode { get; set; } = string.Empty;
           /// <summary>
           /// 岗位名称 
           ///</summary>
           [SugarColumn(ColumnName = "PostName")]
           public string PostName { get; set; } = string.Empty;

           /// <summary>
           /// 描述 
           ///</summary>
           [SugarColumn(ColumnName = "Remark")]
           public string? Remark { get; set; }
          

        




           /// <summary>
           /// Desc_New:创建时间
           /// Default_New:
           /// Nullable_New:True
           /// </summary>           
           [SugarColumn(ColumnName="create_time")]
           public DateTime CreationTime {get;set;}
           [SugarColumn(ColumnName="creator_id")]
           public Guid? CreatorId { get; set; }
           /// <summary>
           /// Desc_New:更新时间
           /// Default_New:
           /// Nullable_New:True
           /// </summary>           
           [SugarColumn(ColumnName="last_modification_time")]
           public DateTime? LastModificationTime {get;set;}
           [SugarColumn(ColumnName="last_modifier_id")]
           public Guid? LastModifierId { get; set; }
           [SugarColumn(ColumnName="is_deleted")]
           public bool IsDeleted { get; set; }
           [SugarColumn(ColumnName="order_num")]
           public int OrderNum { get; set; }
           [SugarColumn(ColumnName="state")]
           public bool State { get; set; }
    }
}
