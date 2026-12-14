using E.ABP.Modules.WorkflowManagement.Application.Contracts.Dtos;
using E.ABP.Modules.WorkflowManagement.Application.Services;
using Shouldly;

namespace E.ABP.Modules.WorkflowManagement.Application.Test;

public class WorkflowManagementServiceTests
{
    [Fact]
    public async Task UpsertAsync_Should_Create_Item()
    {
        var service = new WorkflowManagementService(new InMemoryWorkflowDefinitionStore());

        var item = await service.UpsertAsync(new UpsertWorkflowDefinitionInput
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
        var service = new WorkflowManagementService(new InMemoryWorkflowDefinitionStore());

        await service.UpsertAsync(new UpsertWorkflowDefinitionInput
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
        var service = new WorkflowManagementService(new InMemoryWorkflowDefinitionStore());

        await Should.ThrowAsync<UserFriendlyException>(() => service.UpsertAsync(new UpsertWorkflowDefinitionInput
        {
            Key = string.Empty,
            Name = "Invalid"
        }));
    }
}
