using E.ABP.Framework.BlobStoring.Qiniu.Options;
using E.ABP.Framework.BlobStoring.Qiniu.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Framework.BlobStoring.Qiniu;

[DependsOn(typeof(EABPFrameworkBlobStoringAbstractionsModule))]
public class EABPFrameworkBlobStoringQiniuModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient();
        context.Services.Configure<QiniuBlobOptions>(_ => { });

        context.Services.AddSingleton<QiniuBlobProvider>();
        context.Services.AddSingleton<IBlobProvider>(sp => sp.GetRequiredService<QiniuBlobProvider>());
    }
}
