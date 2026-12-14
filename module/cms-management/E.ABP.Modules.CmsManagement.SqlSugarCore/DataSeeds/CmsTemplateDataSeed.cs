using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.CmsManagement.Domain.Models;
using E.ABP.Modules.CmsManagement.Domain.Shared.Cms;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.CmsManagement.SqlSugarCore.DataSeeds;

public class CmsTemplateDataSeed : IDataSeedContributor, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public CmsTemplateDataSeed(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        var exists = await _dbContext.SqlSugarClient.Queryable<CmsTemplate>()
            .AnyAsync(x => x.Key == "default-page" && x.TenantId == null);
        if (exists)
        {
            return;
        }

        var now = DateTime.UtcNow;
        await _dbContext.SqlSugarClient.Insertable(new CmsTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = null,
            Name = "Default Page",
            Key = "default-page",
            TemplateType = CmsTemplateTypes.Page,
            Engine = "simple-html",
            Content = "<article class=\"cms-article\"><header class=\"cms-article__header\"><p class=\"cms-article__eyebrow\">{{ entityType }}</p><h1>{{ title }}</h1><p class=\"cms-article__excerpt\">{{ excerpt }}</p></header><section class=\"cms-article__body\">{{ content }}</section></article>",
            Description = "System seeded default public page template.",
            CacheSeconds = 300,
            IsEnabled = true,
            IsDefault = true,
            AllowedVariablesJson = "[\"entityType\",\"title\",\"excerpt\",\"content\",\"routePath\",\"publishedTime\"]",
            CreationTime = now
        }).ExecuteCommandAsync();
    }
}
