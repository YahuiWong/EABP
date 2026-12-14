using E.ABP.Modules.ReportManagement.Application.Contracts.Dtos;
using E.ABP.Modules.ReportManagement.Application.Services;
using Shouldly;

namespace E.ABP.Modules.ReportManagement.Application.Test;

public class ReportManagementServiceTests
{
    [Fact]
    public async Task UpsertAsync_Should_Create_Item()
    {
        var service = new ReportManagementService(new InMemoryReportDefinitionStore());

        var item = await service.UpsertAsync(new UpsertReportDefinitionInput
        {
            Key = "core.default",
            Name = "Core Default",
            Description = "default definition"
        });

        item.Key.ShouldBe("core.default");
        item.Name.ShouldBe("Core Default");
    }

    [Fact]
    public async Task DeleteAsync_Should_Remove_Item()
    {
        var service = new ReportManagementService(new InMemoryReportDefinitionStore());

        await service.UpsertAsync(new UpsertReportDefinitionInput
        {
            Key = "demo.item",
            Name = "Demo"
        });

        await service.DeleteAsync("demo.item");

        var list = await service.GetListAsync();
        list.Any(x => x.Key == "demo.item").ShouldBeFalse();
    }

    [Fact]
    public async Task UpsertAsync_Should_Throw_For_Empty_Key()
    {
        var service = new ReportManagementService(new InMemoryReportDefinitionStore());

        await Should.ThrowAsync<UserFriendlyException>(() => service.UpsertAsync(new UpsertReportDefinitionInput
        {
            Key = string.Empty,
            Name = "Invalid"
        }));
    }
}
