using System.Text.Json;
using E.ABP.Cli.Cli;

namespace E.ABP.Cli.Composition;

public sealed class CompositionArtifactsWriter
{
    private sealed record ModulePackageReference(string Module, string PackageId, string Version);

    private static readonly Dictionary<string, string> ModulePackageMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["rbac"] = "E.ABP.Framework.Rbac.Application",
        ["tenant"] = "E.ABP.Modules.TenantManagement.Application",
        ["setting"] = "E.ABP.Modules.SettingManagement.Application",
        ["email"] = "E.ABP.Modules.EmailManagement.Application",
        ["feature"] = "E.ABP.Modules.FeatureManagement.Application",
        ["audit"] = "E.ABP.Modules.AuditLogging.Application",
        ["file"] = "E.ABP.Modules.FileManagement.Application",
        ["language"] = "E.ABP.Modules.LanguageManagement.Application",
        ["notification"] = "E.ABP.Modules.NotificationManagement.Application",
        ["cms"] = "E.ABP.Modules.CmsManagement.Application"
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public Task WriteAsync(string projectRootPath, NewCommandOptions options, ResolvedComposition composition)
    {
        EnsureTargetDirectory(projectRootPath);

        Directory.CreateDirectory(projectRootPath);
        Directory.CreateDirectory(Path.Combine(projectRootPath, "docs"));
        Directory.CreateDirectory(Path.Combine(projectRootPath, "src", $"{options.ProjectName}.Host"));
        Directory.CreateDirectory(Path.Combine(projectRootPath, "tests", $"{options.ProjectName}.SmokeTests"));

        WriteManifest(projectRootPath, options, composition);
        WriteDependencies(projectRootPath, composition);
        var modulePackages = ResolveModulePackageReferences(composition.Modules);
        WriteModulePackages(projectRootPath, modulePackages);
        WriteAppSettings(projectRootPath, options, composition);
        WriteHostProject(projectRootPath, options.ProjectName, modulePackages);
        WriteSmokeTestProject(projectRootPath, options.ProjectName);

        return Task.CompletedTask;
    }

    private static void EnsureTargetDirectory(string projectRootPath)
    {
        if (!Directory.Exists(projectRootPath))
        {
            return;
        }

        if (Directory.EnumerateFileSystemEntries(projectRootPath).Any())
        {
            throw new InvalidOperationException($"Target directory '{projectRootPath}' is not empty.");
        }
    }

    private static void WriteManifest(string projectRootPath, NewCommandOptions options, ResolvedComposition composition)
    {
        var manifest = new
        {
            projectName = options.ProjectName,
            profile = composition.Profile,
            modules = composition.Modules,
            generatedAtUtc = DateTime.UtcNow,
            targetFramework = "net10.0",
            templateVersion = "v1"
        };

        var path = Path.Combine(projectRootPath, "docs", "module-manifest.json");
        File.WriteAllText(path, JsonSerializer.Serialize(manifest, JsonOptions));
    }

    private static void WriteDependencies(string projectRootPath, ResolvedComposition composition)
    {
        var dependencyFile = new
        {
            modules = composition.Dependencies
        };

        var path = Path.Combine(projectRootPath, "docs", "module-dependencies.json");
        File.WriteAllText(path, JsonSerializer.Serialize(dependencyFile, JsonOptions));
    }

    private static void WriteModulePackages(string projectRootPath, IReadOnlyList<ModulePackageReference> modulePackages)
    {
        var packageFile = new
        {
            source = "nuget",
            version = "1.0.0",
            modules = modulePackages.Select(x => new
            {
                module = x.Module,
                packageId = x.PackageId,
                version = x.Version
            })
        };

        var path = Path.Combine(projectRootPath, "docs", "module-packages.json");
        File.WriteAllText(path, JsonSerializer.Serialize(packageFile, JsonOptions));
    }

    private static void WriteAppSettings(string projectRootPath, NewCommandOptions options, ResolvedComposition composition)
    {
        var appSettings = new
        {
            ConnectionStrings = new
            {
                Default = BuildConnectionString(options.ProjectName, options.DbProvider)
            },
            Database = new
            {
                Provider = options.DbProvider
            },
            Cache = new
            {
                Provider = options.CacheProvider
            },
            Jobs = new
            {
                Provider = options.JobsProvider
            },
            UI = new
            {
                Provider = options.UiProvider
            },
            Eabp = new
            {
                Profile = composition.Profile,
                Modules = composition.Modules
            }
        };

        var path = Path.Combine(projectRootPath, "appsettings.generated.json");
        File.WriteAllText(path, JsonSerializer.Serialize(appSettings, JsonOptions));
    }

    private static string BuildConnectionString(string projectName, string dbProvider)
    {
        return dbProvider.ToLowerInvariant() switch
        {
            "mysql" => $"Server=127.0.0.1;Port=3306;Database={projectName};Uid=root;Pwd=123456;",
            "sqlserver" => $"Server=127.0.0.1,1433;Database={projectName};User Id=sa;Password=Your_password123;TrustServerCertificate=True;",
            "pgsql" => $"Host=127.0.0.1;Port=5432;Database={projectName};Username=postgres;Password=postgres;",
            _ => $"Data Source={projectName}.db"
        };
    }

    private static void WriteHostProject(string projectRootPath, string projectName, IReadOnlyList<ModulePackageReference> modulePackages)
    {
        var hostDir = Path.Combine(projectRootPath, "src", $"{projectName}.Host");
        var csprojPath = Path.Combine(hostDir, $"{projectName}.Host.csproj");
        var programPath = Path.Combine(hostDir, "Program.cs");

        var packageReferences = string.Join(
            Environment.NewLine,
            modulePackages.Select(x => $"    <PackageReference Include=\"{x.PackageId}\" Version=\"{x.Version}\" />"));

        var csprojContent = $$"""
                              <Project Sdk="Microsoft.NET.Sdk">
                                <PropertyGroup>
                                  <OutputType>Exe</OutputType>
                                  <TargetFramework>net10.0</TargetFramework>
                                  <ImplicitUsings>enable</ImplicitUsings>
                                  <Nullable>enable</Nullable>
                                  <UseEabpModulePackages>false</UseEabpModulePackages>
                                </PropertyGroup>

                                <ItemGroup Condition="'$(UseEabpModulePackages)' == 'true'">
                              {{packageReferences}}
                                </ItemGroup>
                              </Project>
                              """;

        File.WriteAllText(csprojPath, csprojContent);

        File.WriteAllText(programPath, $"Console.WriteLine(\"{projectName} bootstrap ready.\");\n");
    }

    private static IReadOnlyList<ModulePackageReference> ResolveModulePackageReferences(IReadOnlyList<string> modules)
    {
        var result = new List<ModulePackageReference>();
        foreach (var module in modules)
        {
            if (!ModulePackageMap.TryGetValue(module, out var packageId))
            {
                continue;
            }

            result.Add(new ModulePackageReference(module, packageId, "1.0.0"));
        }

        return result;
    }

    private static void WriteSmokeTestProject(string projectRootPath, string projectName)
    {
        var testDir = Path.Combine(projectRootPath, "tests", $"{projectName}.SmokeTests");
        var csprojPath = Path.Combine(testDir, $"{projectName}.SmokeTests.csproj");
        var testPath = Path.Combine(testDir, "ModuleManifestSmokeTests.cs");

        File.WriteAllText(csprojPath, """
                                   <Project Sdk="Microsoft.NET.Sdk">
                                     <PropertyGroup>
                                       <TargetFramework>net10.0</TargetFramework>
                                       <Nullable>enable</Nullable>
                                       <ImplicitUsings>enable</ImplicitUsings>
                                     </PropertyGroup>

                                     <ItemGroup>
                                       <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.3.0" />
                                       <PackageReference Include="xunit" Version="2.9.3" />
                                       <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
                                     </ItemGroup>

                                     <ItemGroup>
                                       <Using Include="Xunit" />
                                     </ItemGroup>
                                   </Project>
                                   """);

        var testCode = """
                       using System.Text.Json;

                       namespace __PROJECT_NAME__.SmokeTests;

                       public class ModuleManifestSmokeTests
                       {
                           [Fact]
                           [Trait("Category", "Smoke")]
                           public void ModuleManifest_Should_Exist_And_Contain_Modules()
                           {
                               var root = FindProjectRoot();
                               var manifestPath = Path.Combine(root, "docs", "module-manifest.json");

                               Assert.True(File.Exists(manifestPath));

                               using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
                               var modules = doc.RootElement.GetProperty("modules").EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrWhiteSpace(x));
                               Assert.NotEmpty(modules);
                           }

                           private static string FindProjectRoot()
                           {
                               var current = new DirectoryInfo(AppContext.BaseDirectory);

                               while (current is not null)
                               {
                                   if (File.Exists(Path.Combine(current.FullName, "docs", "module-manifest.json")))
                                   {
                                       return current.FullName;
                                   }

                                   current = current.Parent;
                               }

                               throw new InvalidOperationException("Cannot locate generated project root.");
                           }
                       }
                       """
            .Replace("__PROJECT_NAME__", projectName, StringComparison.Ordinal);

        File.WriteAllText(testPath, testCode);
    }
}
