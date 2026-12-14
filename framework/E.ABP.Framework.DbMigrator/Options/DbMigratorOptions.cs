namespace E.ABP.Framework.DbMigrator.Options;

public class DbMigratorOptions
{
    public string ServiceName { get; set; } = string.Empty;

    public string ScriptRootPath { get; set; } = "dbmigrations";

    public List<string> EntityAssemblies { get; set; } = [];

    public bool EnableCodeFirst { get; set; } = true;

    public bool EnableScriptMigration { get; set; } = true;

    public bool EnableDataSeed { get; set; } = true;
}
