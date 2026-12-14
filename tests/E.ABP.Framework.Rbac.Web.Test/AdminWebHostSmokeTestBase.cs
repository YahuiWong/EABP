namespace E.ABP.Framework.Rbac.Test;

using E.ABP.Modules.Admin.Web;

public class AdminWebHostSmokeTestBase : WebHostSmokeTestBase<EABPModulesAdminWebModule>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"eabp-admin-host-smoke-{Guid.NewGuid():N}.db");

    protected override string AppSettingsFileName => "appsettings.admin-host.json";

    protected override IReadOnlyDictionary<string, string?> GetConfigurationOverrides()
    {
        return new Dictionary<string, string?>
        {
            ["App:SelfUrl"] = "http://127.0.0.1:19011",
            ["DbConnOptions:Url"] = $"DataSource={_dbPath}",
        };
    }

    public override void Dispose()
    {
        base.Dispose();
        if (File.Exists(_dbPath))
        {
            File.Delete(_dbPath);
        }
    }
}
