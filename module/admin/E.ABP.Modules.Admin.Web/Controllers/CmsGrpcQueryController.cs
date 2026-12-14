using E.ABP.Modules.CmsManagement.Grpc.Contracts;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.Admin.Web.Controllers;

[Authorize]
[ApiController]
[Route("api/app/grpc/cms")]
public class CmsGrpcQueryController : ControllerBase
{
    private readonly CmsRealtimeQuery.CmsRealtimeQueryClient _client;
    private readonly ICurrentTenant _currentTenant;

    public CmsGrpcQueryController(
        CmsRealtimeQuery.CmsRealtimeQueryClient client,
        ICurrentTenant currentTenant)
    {
        _client = client;
        _currentTenant = currentTenant;
    }

    [AllowAnonymous]
    [HttpGet("summary")]
    public async Task<CmsSummaryView> GetSummaryAsync(Guid? tenantId, CancellationToken cancellationToken)
    {
        var finalTenantId = tenantId ?? _currentTenant.Id;
        if (!finalTenantId.HasValue)
        {
            throw new UserFriendlyException("tenantId is required.");
        }

        try
        {
            var reply = await _client.GetSummaryAsync(
                new CmsSummaryRequest { TenantId = finalTenantId.Value.ToString("D") },
                deadline: DateTime.UtcNow.AddMilliseconds(800),
                cancellationToken: cancellationToken);

            return new CmsSummaryView
            {
                TenantId = reply.TenantId,
                PageCount = reply.PageCount,
                BlogCount = reply.BlogCount,
                PostCount = reply.PostCount,
                MenuCount = reply.MenuCount,
                CommentCount = reply.CommentCount,
                TagCount = reply.TagCount,
                MediaCount = reply.MediaCount
            };
        }
        catch (RpcException ex)
        {
            throw new UserFriendlyException($"CMS gRPC query failed: {ex.StatusCode} {ex.Status.Detail}");
        }
    }

    public class CmsSummaryView
    {
        public string TenantId { get; set; } = string.Empty;

        public long PageCount { get; set; }

        public long BlogCount { get; set; }

        public long PostCount { get; set; }

        public long MenuCount { get; set; }

        public long CommentCount { get; set; }

        public long TagCount { get; set; }

        public long MediaCount { get; set; }
    }
}
