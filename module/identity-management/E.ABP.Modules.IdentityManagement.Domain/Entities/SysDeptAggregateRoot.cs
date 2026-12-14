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
    ///部门表
    ///</summary>
    [SugarTable("sys_dept")]
  
    public partial class SysDeptAggregateRoot: AggregateRoot<Guid>, ISoftDelete, IAuditedObject, IOrderNum, IState
    {
           public SysDeptAggregateRoot(){


           }
           public SysDeptAggregateRoot(Guid id) : base(id){


           }
           /// <summary>
            /// Desc_New:主键
            /// Default_New:
            /// Nullable_New:False
            /// </summary>           
           [SugarColumn(IsPrimaryKey=true,ColumnName="id")]
           public override Guid Id { get; protected set; }

           // /// <summary>
           //  /// Desc_New:部门名称
           //  /// Default_New:
           //  /// Nullable_New:False
           //  /// </summary>           
           // [SugarColumn(ColumnName="name")]
           // public string Name {get;set;}
           [SugarColumn(ColumnName="remark")]
           public string? Remark {get;set;}
           /// <summary>
            /// Desc_New:父节点id
            /// Default_New:0
            /// Nullable_New:False
            /// </summary>           
           [SugarColumn(ColumnName="parent_id")]
           public Guid ParentId {get;set;}

           // /// <summary>
           //  /// Desc_New:父节点id路径
           //  /// Default_New:
           //  /// Nullable_New:True
           //  /// </summary>           
           // [SugarColumn(ColumnName="tree_path")]
           // public string TreePath {get;set;}
           //
           // /// <summary>
           //  /// Desc_New:显示顺序
           //  /// Default_New:0
           //  /// Nullable_New:True
           //  /// </summary>           
           // [SugarColumn(ColumnName="sort")]
           // public int? Sort {get;set;}
           //
           // /// <summary>
           //  /// Desc_New:状态(1:正常;0:禁用)
           //  /// Default_New:1
           //  /// Nullable_New:False
           //  /// </summary>           
           // [SugarColumn(ColumnName="status")]
           // public byte Status {get;set;}
           //
           // /// <summary>
           //  /// Desc_New:逻辑删除标识(1:已删除;0:未删除)
           //  /// Default_New:0
           //  /// Nullable_New:True
           //  /// </summary>           
           // [SugarColumn(ColumnName="deleted")]
           // public byte? Deleted {get;set;}

        


           /// <summary>
           /// 部门名称 
           ///</summary>
           public string DeptName { get; set; }
           /// <summary>
           /// 部门编码 
           ///</summary>
           [SugarColumn(ColumnName = "DeptCode")]
           public string DeptCode { get; set; }
           /// <summary>
           /// 负责人 
           ///</summary>
           [SugarColumn(ColumnName = "Leader")]
           public string? Leader { get; set; }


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
           [SugarColumn(IsIgnore = true)] 
           public List<SysDeptAggregateRoot>? Children { get; set; }
           
    }
}
