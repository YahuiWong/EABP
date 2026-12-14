using E.ABP.Framework.Mapster;

namespace E.ABP.Framework.Mapster.Test;


[DependsOn(
    typeof(EABPFrameworkMapsterModule)
    
)]
public class EABPFrameworkMapsterTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
    }
}