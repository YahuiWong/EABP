using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace E.ABP.Framework.Ddd.Application.Contracts
{
    /// <summary>
    /// EABP框架DDD应用层契约模块
    /// </summary>
    [DependsOn(typeof(AbpDddApplicationContractsModule))]
    public class EABPFrameworkDddApplicationContractsModule : AbpModule
    {
    }
}
