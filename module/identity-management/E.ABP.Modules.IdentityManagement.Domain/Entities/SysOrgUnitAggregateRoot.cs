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
    ///组织单元表（独立于部门表）
    ///</summary>
    [SugarTable("sys_org_unit")]

    public partial class SysOrgUnitAggregateRoot: AggregateRoot<Guid>, ISoftDelete, IAuditedObject, IOrderNum, IState
    {
           public SysOrgUnitAggregateRoot(){
           }

           public SysOrgUnitAggregateRoot(Guid id) : base(id){
           }

           /// <summary>
            /// 主键
            /// </summary>
           [SugarColumn(IsPrimaryKey=true,ColumnName="id")]
           public override Guid Id { get; protected set; }

           /// <summary>
           /// 组织单元名称
           ///</summary>
           [SugarColumn(ColumnName="org_unit_name")]
           public string OrgUnitName { get; set; } = string.Empty;

           /// <summary>
           /// 组织单元编码
           ///</summary>
           [SugarColumn(ColumnName = "org_unit_code")]
           public string OrgUnitCode { get; set; } = string.Empty;

           /// <summary>
           /// 负责人
           ///</summary>
           [SugarColumn(ColumnName = "leader")]
           public string? Leader { get; set; }

           /// <summary>
           /// 父节点id
           /// </summary>
           [SugarColumn(ColumnName="parent_id")]
           public Guid ParentId {get;set;}

           /// <summary>
           /// 描述
           ///</summary>
           [SugarColumn(ColumnName="remark")]
           public string? Remark { get; set; }

           /// <summary>
           /// 创建时间
           /// </summary>
           [SugarColumn(ColumnName="create_time")]
           public DateTime CreationTime {get;set;}

           [SugarColumn(ColumnName="creator_id")]
           public Guid? CreatorId { get; set; }

           /// <summary>
           /// 更新时间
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

           [SugarColumn(IsIgnore = true)]
           public List<SysOrgUnitAggregateRoot>? Children { get; set; }
    }
}
