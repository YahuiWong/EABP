using E.ABP.Framework.BlobStoring;
using E.ABP.Framework.BlobStoring.Qiniu;
using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.FileManagement.Application.Contracts;
using E.ABP.Modules.FileManagement.Application.Options;
using E.ABP.Modules.FileManagement.Application.Providers;
using E.ABP.Modules.FileManagement.Application.Services;
using E.ABP.Modules.FileManagement.Domain;
using E.ABP.Modules.FileManagement.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.FileManagement.Application;

[DependsOn(
    typeof(EABPModulesFileManagementApplicationContractsModule),
    typeof(EABPModulesFileManagementDomainModule),
    typeof(EABPFrameworkBlobStoringQiniuModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesFileManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Configure<LocalBlobOptions>(_ => { });

        context.Services.AddSingleton<IFileMetadataStore, InMemoryFileMetadataStore>();
        context.Services.AddSingleton<InMemoryBlobProvider>();
        context.Services.AddSingleton<LocalBlobProvider>();
        context.Services.AddSingleton<IBlobProvider>(sp => sp.GetRequiredService<InMemoryBlobProvider>());
        context.Services.AddSingleton<IBlobProvider>(sp => sp.GetRequiredService<LocalBlobProvider>());
        context.Services.AddSingleton<IBlobProviderResolver, BlobProviderResolver>();
    }
}
