namespace E.ABP.Framework.Core.Test;


[DependsOn(
    typeof(EABPFrameworkCoreModule)
    
)]
public class EABPFrameworkCoreTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
    }
}