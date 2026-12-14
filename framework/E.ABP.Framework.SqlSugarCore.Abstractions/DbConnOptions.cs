using SqlSugar;
using ArgumentException = System.ArgumentException;

namespace E.ABP.Framework.SqlSugarCore.Abstractions
{
    /// <summary>
    /// 数据库连接配置选项
    /// </summary>
    public class DbConnOptions
    {
        /// <summary>
        /// 主数据库连接字符串
        /// 如果开启多租户，此为默认租户数据库
        /// </summary>
        public string? Url { get; set; }

        /// <summary>
        /// 数据库类型
        /// </summary>
        public DbType? DbType { get; set; }

        /// <summary>
        /// 是否启用种子数据初始化
        /// </summary>
        public bool EnabledDbSeed { get; set; } = false;

        /// <summary>
        /// 是否启用驼峰命名转下划线命名
        /// </summary>
        public bool EnableUnderLine { get; set; } = false;

        /// <summary>
        /// 是否启用Code First模式
        /// </summary>
        public bool EnabledCodeFirst { get; set; } = false;

        /// <summary>
        /// 是否启用SQL日志记录
        /// </summary>
        public bool EnabledSqlLog { get; set; } = true;

        /// <summary>
        /// 是否启用实体变更事件发布
        /// 关闭后可避免在 MQ 不可用时的写请求阻塞（推荐开发环境关闭）。
        /// </summary>
        public bool EnableEntityChangeEvents { get; set; } = true;

        /// <summary>
        /// 实体类所在程序集名称列表
        /// </summary>
        public List<string>? EntityAssembly { get; set; }

        /// <summary>
        /// 是否启用读写分离
        /// </summary>
        public bool EnabledReadWrite { get; set; } = false;

        /// <summary>
        /// 只读数据库连接字符串列表
        /// </summary>
        public List<string>? ReadUrl { get; set; }

        /// <summary>
        /// 是否启用SaaS多租户
        /// </summary>
        public bool EnabledSaasMultiTenancy { get; set; } = false;

        /// <summary>
        /// 当前服务名称（用于解析租户“服务维度”连接配置）。
        /// 建议在每个微服务主机中设置为唯一值，例如：admin、cms、payment。
        /// </summary>
        public string? ServiceName { get; set; }

        /// <summary>
        /// 是否启用模块维度连接路由。
        /// 启用后，未声明 ConnectionStringNameAttribute 的实体会按命名空间中的模块名推导连接名，
        /// 例如 E.ABP.Modules.CmsManagement.* => CmsManagement。
        /// </summary>
        public bool EnableModuleConnectionRouting { get; set; } = false;

        /// <summary>
        /// 模块名到连接名的映射。
        /// Key 支持模块名（如 CmsManagement）或命名空间前缀（如 E.ABP.Modules.CmsManagement）。
        /// Value 为目标连接名（如 CmsDb）。
        /// </summary>
        public Dictionary<string, string> ModuleConnectionNameMap { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// SQLite 种子初始化锁冲突重试次数
        /// </summary>
        public int DbSeedSqliteRetryCount { get; set; } = 5;

        /// <summary>
        /// SQLite 种子初始化锁冲突重试间隔（毫秒）
        /// </summary>
        public int DbSeedSqliteRetryDelayMs { get; set; } = 200;

        /// <summary>
        /// SQLite 是否启用 WAL 日志模式
        /// </summary>
        public bool SqliteEnableWal { get; set; } = true;

        /// <summary>
        /// SQLite busy timeout（毫秒）
        /// </summary>
        public int SqliteBusyTimeoutMs { get; set; } = 5000;

        /// <summary>
        /// SQLite 是否将同步策略设置为 NORMAL
        /// </summary>
        public bool SqliteSynchronousNormal { get; set; } = true;

        /// <summary>
        /// SQLite 写入遇锁重试次数
        /// </summary>
        public int SqliteWriteRetryCount { get; set; } = 5;

        /// <summary>
        /// SQLite 写入遇锁重试基础间隔（毫秒）
        /// </summary>
        public int SqliteWriteRetryDelayMs { get; set; } = 80;
    }
}
