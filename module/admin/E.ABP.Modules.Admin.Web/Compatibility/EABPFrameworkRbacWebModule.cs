using Volo.Abp.Modularity;

namespace E.ABP.Framework.Rbac.Web;

[DependsOn(typeof(E.ABP.Modules.Admin.Web.EABPModulesAdminWebModule))]
public class EABPFrameworkRbacWebModule : AbpModule
{
}
