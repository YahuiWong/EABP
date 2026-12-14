using System;
using System.Linq;
using System.Text;
using E.ABP.Framework.Core.Data;
using E.ABP.Framework.Core.Helper;
using E.ABP.Framework.Rbac.Domain.Entities.ValueObjects;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using SqlSugar;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;

namespace E.ABP.Framework.Rbac.Domain.Entities
{
    ///<summary>
    ///用户信息表
    ///</summary>
    [SugarTable("sys_user")]
    public partial class SysUserAggregateRoot : Entity<Guid>, IAuditedObject, ISoftDelete, IOrderNum, IState
    {
           public SysUserAggregateRoot(){


           }
           public SysUserAggregateRoot(string userName, string password, long? phone, string? nick = null)
           {
            Username = userName;
            Name = userName;
            Email = string.Empty;
            EncryPassword.Password = password;
            Phone = phone;
            Nick =string.IsNullOrWhiteSpace(nick)?"萌新-"+userName:nick.Trim();
            State = true;
            BuildPassword();
           }

           /// <summary>
           /// Desc_New:
           /// Default_New:
           /// Nullable_New:False
           /// </summary>           
           [SugarColumn(IsPrimaryKey=true,ColumnName="id")]
           public override Guid Id { get; protected set; }

           /// <summary>
            /// Desc_New:用户名
            /// Default_New:
            /// Nullable_New:True
            /// </summary>           
           [SugarColumn(ColumnName="username")]
           public string Username {get;set;}
           
           [SugarColumn(ColumnName="name")]
           public string Name {get;set;}
           /// <summary>
           /// 加密密码
           /// </summary>
           [SugarColumn(IsOwnsOne = true)]
           public EncryPasswordValueObject EncryPassword { get; set; } = new EncryPasswordValueObject();


           /// <summary>
            /// Desc_New:昵称
            /// Default_New:
            /// Nullable_New:True
            /// </summary>           
           [SugarColumn(ColumnName="nick")]
           public string Nick {get;set;}

           /// <summary>
            /// Desc_New:性别((1:男;2:女))
            /// Default_New:1
            /// Nullable_New:True
            /// </summary>           
           [SugarColumn(ColumnName="gender")]
           public GenderEnum? Gender {get;set;}
           [SugarColumn(ColumnName="Address")]
           public string? Address {get;set;}
           [SugarColumn(ColumnName="Age")]
           public int? Age {get;set;}
           [SugarColumn(ColumnName="Introduction")]
           public string? Introduction {get;set;}
           [SugarColumn(ColumnName="Remark")]
           public string? Remark {get;set;}
    

           /// <summary>
            /// Desc_New:部门ID
            /// Default_New:
            /// Nullable_New:True
            /// </summary>           
           [SugarColumn(ColumnName="dept_id")]
           public Guid? DeptId {get;set;}

           /// <summary>
            /// Desc_New:用户头像
            /// Default_New:
            /// Nullable_New:True
            /// </summary>           
           [SugarColumn(ColumnName="icon")]
            /// <summary>
            /// 头像
            /// </summary>
            public string? Icon { get; set; }


    
           /// <summary>
           /// 电话
           /// </summary>
           public long? Phone { get; set; }

           /// <summary>
            /// Desc_New:用户状态((1:正常;0:禁用))
            /// Default_New:1
            /// Nullable_New:True
            /// </summary>           
           [SugarColumn(ColumnName="status")]
           public byte? Status {get;set;}

           /// <summary>
            /// Desc_New:用户邮箱
            /// Default_New:
            /// Nullable_New:True
            /// </summary>           
           [SugarColumn(ColumnName="email")]
           public string Email {get;set;}

           /// <summary>
            /// Desc_New:逻辑删除标识(0:未删除;1:已删除)
            /// Default_New:0
            /// Nullable_New:True
            /// </summary>           
           [SugarColumn(ColumnName="deleted")]
           public byte? Deleted {get;set;}

           /// <summary>
            /// Desc_New:创建时间
            /// Default_New:
            /// Nullable_New:True
            /// </summary>           
           [SugarColumn(ColumnName="create_time")]
           public DateTime CreationTime {get;set;}

    
           [SugarColumn(ColumnName="creator_id")]
           public Guid? CreatorId { get; set; }
           [SugarColumn(ColumnName="last_modification_time")]
           public DateTime? LastModificationTime { get; set; }
           [SugarColumn(ColumnName="last_modifier_id")]
           public Guid? LastModifierId { get; set; }
           [SugarColumn(ColumnName="is_deleted")]
           public bool IsDeleted { get; set; }
           [SugarColumn(ColumnName="order_num")]
           public int OrderNum { get; set; }
           [SugarColumn(ColumnName="state")]
           public bool State { get; set; }
           
           /// <summary>
           /// 角色
           /// </summary>
           [Navigate(typeof(SysUserRoleEntity), nameof(SysUserRoleEntity.UserId), nameof(SysUserRoleEntity.RoleId))]
           public List<SysRoleAggregateRoot> Roles { get; set; }

           /// <summary>
           /// 岗位
           /// </summary>

           [Navigate(typeof(SysUserPostEntity), nameof(SysUserPostEntity.UserId), nameof(SysUserPostEntity.PostId))]
           public List<SysPostAggregateRoot> Posts { get; set; }

           /// <summary>
           /// 部门
           /// </summary>

           [Navigate(NavigateType.OneToOne, nameof(DeptId))]
           public SysDeptAggregateRoot? Dept { get; set; }
           /// <summary>
           /// 构建密码，MD5盐值加密
           /// </summary>
           public SysUserAggregateRoot BuildPassword(string password = null)
           {
            //如果不传值，那就把自己的password当作传进来的password
            if (password == null)
            {
             if (EncryPassword?.Password == null)
             {
              throw new ArgumentNullException(nameof(EncryPassword.Password));
             }
             password = EncryPassword.Password;
            }
            EncryPassword.Salt = MD5Helper.GenerateSalt();
            EncryPassword.Password = MD5Helper.SHA2Encode(password, EncryPassword.Salt);
            return this;
           }
           /// <summary>
           /// 判断密码和加密后的密码是否相同
           /// </summary>
           /// <param name="password"></param>
           /// <returns></returns>
           public bool JudgePassword(string password)
           {
            if (EncryPassword.Salt is null)
            {
             throw new ArgumentNullException(EncryPassword.Salt);
            }
            var p = MD5Helper.SHA2Encode(password, EncryPassword.Salt);
            if (EncryPassword.Password == MD5Helper.SHA2Encode(password, EncryPassword.Salt))
            {
             return true;
            }
            return false;
           }

    }
}
