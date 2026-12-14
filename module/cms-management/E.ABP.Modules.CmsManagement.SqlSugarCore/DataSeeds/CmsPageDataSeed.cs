using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.CmsManagement.Domain.Models;
using E.ABP.Modules.CmsManagement.Domain.Shared.Enums;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.CmsManagement.SqlSugarCore.DataSeeds;

public class CmsPageDataSeed : IDataSeedContributor, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public CmsPageDataSeed(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        var exists = await _dbContext.SqlSugarClient.Queryable<CmsPage>()
            .AnyAsync(x => x.Slug == "home" && x.TenantId == null);
        if (exists)
        {
            return;
        }

        var now = DateTime.UtcNow;
        await _dbContext.SqlSugarClient.Insertable(new CmsPage
        {
            Id = Guid.NewGuid(),
            TenantId = null,
            Title = "Home",
            Slug = "home",
            Content = "<h1>Welcome to E.ABP CMS</h1><p>Build tenant-aware content with E.ABP.</p>",
            ContentJson = "{\"type\":\"html\",\"html\":\"<h1>Welcome to E.ABP CMS</h1><p>Build tenant-aware content with E.ABP.</p>\"}",
            Excerpt = "Welcome to E.ABP CMS",
            Status = CmsPublishStatus.Published,
            IsPublished = true,
            PublishedTime = now,
            CreationTime = now
        }).ExecuteCommandAsync();
    }
}
