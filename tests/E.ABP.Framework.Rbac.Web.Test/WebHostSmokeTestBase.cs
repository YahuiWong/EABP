using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Volo.Abp;

namespace E.ABP.Framework.Rbac.Test;

public abstract class WebHostSmokeTestBase<TModule> : IDisposable
    where TModule : AbpModule
{
    private readonly WebApplication _app;

    protected WebHostSmokeTestBase()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development,
            ApplicationName = typeof(TModule).Assembly.FullName,
        });

        builder.Configuration.Sources.Clear();
        builder.Configuration.SetBasePath(AppContext.BaseDirectory);
        builder.Configuration.AddJsonFile(AppSettingsFileName, optional: false, reloadOnChange: false);

        var overrides = GetConfigurationOverrides();
        if (overrides.Count > 0)
        {
            builder.Configuration.AddInMemoryCollection(overrides);
        }

        builder.Host.UseAutofac();
        ConfigureBuilder(builder);
        builder.Services.AddApplicationAsync<TModule>().GetAwaiter().GetResult();

        _app = builder.Build();
        _app.InitializeApplicationAsync().GetAwaiter().GetResult();
    }

    protected abstract string AppSettingsFileName { get; }

    protected virtual IReadOnlyDictionary<string, string?> GetConfigurationOverrides()
    {
        return new Dictionary<string, string?>();
    }

    protected virtual void ConfigureBuilder(WebApplicationBuilder builder)
    {
    }

    protected TService GetRequiredService<TService>()
        where TService : notnull
    {
        return _app.Services.GetRequiredService<TService>();
    }

    public virtual void Dispose()
    {
        _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}
