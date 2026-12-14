using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Framework.SqlSugarCore.Abstractions
{
    /// <summary>
    /// SqlSugar数据库上下文接口
    /// </summary>
    public interface ISqlSugarDbContext
    {
        /// <summary>
        /// 获取SqlSugar客户端实例
        /// </summary>
        ISqlSugarClient SqlSugarClient { get; }

        /// <summary>
        /// 按连接名获取客户端，连接不存在时自动回退到Default
        /// </summary>
        /// <param name="connectionName">连接名称</param>
        /// <returns>SqlSugar客户端</returns>
        ISqlSugarClient GetConnectionClient(string? connectionName = null);
        
        /// <summary>
        /// 执行数据库备份
        /// </summary>
        void BackupDataBase();
    }
}
