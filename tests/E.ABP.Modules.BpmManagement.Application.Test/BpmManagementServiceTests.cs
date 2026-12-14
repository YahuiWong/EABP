using E.ABP.Modules.BpmManagement.Application.Contracts.Dtos;
using E.ABP.Modules.BpmManagement.Application.Services;
using Shouldly;

namespace E.ABP.Modules.BpmManagement.Application.Test;

public class BpmManagementServiceTests
{
    [Fact]
    public async Task UpsertAsync_Should_Create_Item()
    {
        var service = new BpmManagementService(new InMemoryBpmProcessDefinitionStore());

        var item = await service.UpsertAsync(new UpsertBpmProcessDefinitionInput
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
        var service = new BpmManagementService(new InMemoryBpmProcessDefinitionStore());

        await service.UpsertAsync(new UpsertBpmProcessDefinitionInput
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
        var service = new BpmManagementService(new InMemoryBpmProcessDefinitionStore());

        await Should.ThrowAsync<UserFriendlyException>(() => service.UpsertAsync(new UpsertBpmProcessDefinitionInput
        {
            Key = string.Empty,
            Name = "Invalid"
        }));
    }
}
