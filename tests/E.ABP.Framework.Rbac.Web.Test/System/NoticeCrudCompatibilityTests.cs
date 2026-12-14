using E.ABP.Modules.NotificationManagement.Application.Contracts.Dtos.Notice;
using E.ABP.Modules.NotificationManagement.Application.Contracts.IServices;
using E.ABP.Modules.NotificationManagement.Domain.Shared.Enums;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class NoticeCrudCompatibilityTests : EABPrameworkRbacTestWebBase
{
    private readonly INoticeService _noticeService;

    public NoticeCrudCompatibilityTests()
    {
        _noticeService = GetRequiredService<INoticeService>();
    }

    [Fact]
    public async Task NoticeCrud_Should_Work_After_Module_Split()
    {
        var title = $"Notice-CRUD-{Guid.NewGuid():N}".Substring(0, 24);

        var created = await _noticeService.CreateAsync(new NoticeCreateInput
        {
            Title = title,
            Content = "notice-content",
            Type = NoticeTypeEnum.Popup,
            OrderNum = 10,
            State = true
        });

        created.Id.ShouldNotBe(Guid.Empty);
        created.Title.ShouldBe(title);
        created.Type.ShouldBe(NoticeTypeEnum.Popup);

        var fetched = await _noticeService.GetAsync(created.Id);
        fetched.ShouldNotBeNull();
        fetched!.Content.ShouldBe("notice-content");

        var listed = await _noticeService.GetListAsync(new NoticeGetListInput
        {
            Title = title,
            MaxResultCount = 20,
            SkipCount = 0
        });
        listed.TotalCount.ShouldBeGreaterThan(0);
        listed.Items.Any(x => x.Id == created.Id).ShouldBeTrue();

        var updated = await _noticeService.UpdateAsync(created.Id, new NoticeUpdateInput
        {
            Title = $"{title}-updated",
            Content = "notice-content-updated",
            Type = NoticeTypeEnum.MerryGoRound,
            OrderNum = 11,
            State = false
        });

        updated.Title.ShouldBe($"{title}-updated");
        updated.Type.ShouldBe(NoticeTypeEnum.MerryGoRound);
        updated.OrderNum.ShouldBe(11);
        updated.State.ShouldBeFalse();

        await _noticeService.DeleteAsync(new List<Guid> { created.Id });
        var deleted = await _noticeService.GetAsync(created.Id);
        deleted.ShouldNotBeNull();
        deleted!.IsDeleted.ShouldBeTrue();
    }
}
