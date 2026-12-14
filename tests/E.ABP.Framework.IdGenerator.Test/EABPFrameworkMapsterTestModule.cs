using E.ABP.Framework.IdGenerator;
using Volo.Abp.Modularity;

namespace E.ABP.Framework.IdGenerator.Test;


[DependsOn(
    typeof(EAbpFrameworkIdGeneratorModule)
    
)]
public class EABPFrameworkIdGeneratorTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
    }
}