using E.ABP.Framework.SqlSugarCore;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundWorkers;

using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;
using E.ABP.Framework.SqlSugarCore.Test;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace E.ABP.Framework.Rbac.Test
{
    [DependsOn(
        typeof(EABPFrameworkSqlSugarCoreModule),
        typeof(AbpAutofacModule)
        )]
    public class EABPFrameworkRbacTestModule : AbpModule
    {
        private readonly string _dbFileName = $"eabp-rbac-test-{DateTime.UtcNow:yyyyMMdd_HHmmss_fffffff}-{Guid.NewGuid():N}.db";

        public override void ConfigureServices(ServiceConfigurationContext context)
        {

            context.Services.AddEABPDbContext<EABPTESTDbContext>(c =>
            {
                c.Url = $"DataSource={_dbFileName}";
            });
            // Configure<AbpBackgroundWorkerQuartzOptions>(options =>
            // {
            //     options.IsAutoRegisterEnabled = false;
            // });
            Configure<AbpBackgroundWorkerOptions> (options =>
            {
                options.IsEnabled = false; //禁用作业执行
            });
            Configure<AbpAuditingOptions>(options =>
            {
                options.IsEnabled = false;
            });
            Configure<AbpUnitOfWorkDefaultOptions>(options =>
            {
                options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled;
            });
            Configure<DbConnOptions>(options =>
            {
                options.Url = $"DataSource={_dbFileName}";
            });
            // context.Services.AddTransient<ISqlSugarRepository<SysUserAggregateRoot>, SqlSugarRepository<SysUserAggregateRoot>>();
            // Configure<DbConnOptions>(options =>
            // {
            //     options.Url = $"DataSource=eabp-rbac-test-{DateTime.Now.ToString("yyyyMMdd_HHmmss")}.db";
            // });
      
        }

        public override async Task OnPostApplicationInitializationAsync(ApplicationInitializationContext context)
        {
            await Task.CompletedTask;
        }

    }
}
