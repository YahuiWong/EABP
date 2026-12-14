using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.WebSocket;
using E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos.Notice;
using E.ABP.Modules.NotificationManagement.Application.Contracts.IServices;
using E.ABP.Modules.NotificationManagement.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SqlSugar;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Uow;

namespace E.ABP.Modules.NotificationManagement.Application.Services;

public class NoticeService : EABPCrudAppService<NoticeAggregateRoot, NoticeGetOutputDto, NoticeGetListOutputDto, Guid, NoticeGetListInput, NoticeCreateInput, NoticeUpdateInput>, INoticeService
{
    private readonly ISqlSugarRepository<NoticeAggregateRoot, Guid> _repository;
    private readonly IWebSocketConnectionService _webSocketConnectionService;
    private readonly ILogger<NoticeService> _logger;

    public NoticeService(
        ISqlSugarRepository<NoticeAggregateRoot, Guid> repository,
        IWebSocketConnectionService webSocketConnectionService,
        ILogger<NoticeService> logger)
        : base(repository)
    {
        _repository = repository;
        _webSocketConnectionService = webSocketConnectionService;
        _logger = logger;
    }

    public override async Task<PagedResultDto<NoticeGetListOutputDto>> GetListAsync(NoticeGetListInput input)
    {
        RefAsync<int> total = 0;

        var entities = await _repository._DbQueryable
            .Where(x => !x.IsDeleted)
            .WhereIF(input.Type is not null, x => x.Type == input.Type)
            .WhereIF(!string.IsNullOrEmpty(input.Title), x => x.Title.Contains(input.Title!))
            .WhereIF(input.StartTime is not null && input.EndTime is not null, x => x.CreationTime >= input.StartTime && x.CreationTime <= input.EndTime)
            .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);

        return new PagedResultDto<NoticeGetListOutputDto>(total, await MapToGetListOutputDtosAsync(entities));
    }

    [UnitOfWork(false)]
    public override async Task<NoticeGetOutputDto> CreateAsync(NoticeCreateInput input)
    {
        var created = await base.CreateAsync(input);

        _ = Task.Run(() => TryBroadcastNoticeAsync(
            created.Id,
            input.Type.ToString(),
            input.Title,
            input.Content));

        return created;
    }

    [HttpPost("notice/online/{id}")]
    public async Task SendOnlineAsync([FromRoute] Guid id)
    {
        var entity = await _repository._DbQueryable.FirstAsync(x => x.Id == id && !x.IsDeleted);
        await _webSocketConnectionService.BroadcastNoticeAsync(
            entity.Type.ToString(),
            entity.Title,
            entity.Content);
    }

    [HttpPost("notice/offline/{id}")]
    public async Task SendOfflineAsync([FromRoute] Guid id)
    {
        await SendOnlineAsync(id);
    }

    private async Task TryBroadcastNoticeAsync(Guid noticeId, string noticeType, string title, string content)
    {
        try
        {
            await _webSocketConnectionService.BroadcastNoticeAsync(noticeType, title, content);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "公告创建后自动推送失败。noticeId={NoticeId}", noticeId);
        }
    }
}
