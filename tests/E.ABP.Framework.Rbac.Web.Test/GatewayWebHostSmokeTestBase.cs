using E.ABP.Modules.Gateway.Web;

namespace E.ABP.Framework.Rbac.Test;

public class GatewayWebHostSmokeTestBase : WebHostSmokeTestBase<EABPModulesGatewayWebModule>
{
    protected override string AppSettingsFileName => "appsettings.gateway-host.json";
}
