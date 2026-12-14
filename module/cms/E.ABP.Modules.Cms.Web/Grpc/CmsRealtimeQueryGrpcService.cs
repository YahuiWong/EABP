using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.CmsManagement.Domain.Models;
using E.ABP.Modules.CmsManagement.Grpc.Contracts;
using Grpc.Core;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.Cms.Web.Grpc;

public class CmsRealtimeQueryGrpcService : CmsRealtimeQuery.CmsRealtimeQueryBase
{
    private readonly ISqlSugarDbContext _dbContext;
    private readonly ICurrentTenant _currentTenant;

    public CmsRealtimeQueryGrpcService(ISqlSugarDbContext dbContext, ICurrentTenant currentTenant)
    {
        _dbContext = dbContext;
        _currentTenant = currentTenant;
    }

    public override async Task<CmsSummaryReply> GetSummary(CmsSummaryRequest request, ServerCallContext context)
    {
        var tenantId = ResolveTenantId(request.TenantId);

        var pageCount = await _dbContext.SqlSugarClient.Queryable<CmsPage>().CountAsync(x => x.TenantId == tenantId);
        var blogCount = await _dbContext.SqlSugarClient.Queryable<CmsBlog>().CountAsync(x => x.TenantId == tenantId);
        var postCount = await _dbContext.SqlSugarClient.Queryable<CmsBlogPost>().CountAsync(x => x.TenantId == tenantId);
        var menuCount = await _dbContext.SqlSugarClient.Queryable<CmsMenuItem>().CountAsync(x => x.TenantId == tenantId);
        var commentCount = await _dbContext.SqlSugarClient.Queryable<CmsComment>().CountAsync(x => x.TenantId == tenantId);
        var tagCount = await _dbContext.SqlSugarClient.Queryable<CmsTag>().CountAsync(x => x.TenantId == tenantId);
        var mediaCount = await _dbContext.SqlSugarClient.Queryable<CmsMediaDescriptor>().CountAsync(x => x.TenantId == tenantId);

        return new CmsSummaryReply
        {
            TenantId = tenantId.ToString("D"),
            PageCount = pageCount,
            BlogCount = blogCount,
            PostCount = postCount,
            MenuCount = menuCount,
            CommentCount = commentCount,
            TagCount = tagCount,
            MediaCount = mediaCount
        };
    }

    private Guid ResolveTenantId(string? requestTenantId)
    {
        if (!string.IsNullOrWhiteSpace(requestTenantId) && Guid.TryParse(requestTenantId, out var parsedTenantId))
        {
            return parsedTenantId;
        }

        if (_currentTenant.Id.HasValue)
        {
            return _currentTenant.Id.Value;
        }

        throw new RpcException(new Status(StatusCode.InvalidArgument, "tenantId is required."));
    }
}
