using E.ABP.Modules.FeatureManagement.Application.Contracts.Dtos;
using E.ABP.Modules.FeatureManagement.Application.Services;
using Shouldly;
using Volo.Abp;

namespace E.ABP.Modules.FeatureManagement.Application.Test;

public class FeatureManagementServiceTests
{
    private static FeatureManagementService CreateService()
    {
        return new FeatureManagementService(
            new DefaultFeatureDefinitionProvider(),
            new InMemoryFeatureDefinitionStore(),
            new InMemoryFeatureValueStore());
    }

    [Fact]
    public async Task GetDefinitionsAsync_Should_Return_Default_Definitions()
    {
        var service = CreateService();
        var definitions = await service.GetDefinitionsAsync();

        definitions.Count.ShouldBeGreaterThan(0);
        definitions.Any(x => x.Key == "System.FileUpload" && x.DefaultValue == "true").ShouldBeTrue();
    }

    [Fact]
    public async Task GetValuesAsync_Should_Apply_Tenant_Override()
    {
        var service = CreateService();
        var tenantId = Guid.NewGuid();

        await service.SetValueAsync(new SetFeatureValueInput
        {
            Key = "System.FileUpload",
            Value = "false",
            TenantId = tenantId
        });

        var values = await service.GetValuesAsync(tenantId);
        var feature = values.Single(x => x.Key == "System.FileUpload");

        feature.Value.ShouldBe("false");
        feature.IsOverridden.ShouldBeTrue();
    }

    [Fact]
    public async Task Host_Tenant_Guid_Empty_Should_Be_Treated_As_Null()
    {
        var service = CreateService();

        await service.SetValueAsync(new SetFeatureValueInput
        {
            Key = "System.FileUpload",
            Value = "false",
            TenantId = Guid.Empty
        });

        var hostValue = await service.GetValueAsync("System.FileUpload");
        hostValue.Value.ShouldBe("false");
        hostValue.IsOverridden.ShouldBeTrue();
    }

    [Fact]
    public async Task IsEnabledAsync_Should_Parse_Value_Correctly()
    {
        var service = CreateService();

        (await service.IsEnabledAsync("System.FileUpload")).ShouldBeTrue();

        await service.SetValueAsync(new SetFeatureValueInput
        {
            Key = "System.FileUpload",
            Value = "false"
        });

        (await service.IsEnabledAsync("System.FileUpload")).ShouldBeFalse();
    }

    [Fact]
    public async Task SetValueAsync_Should_Throw_When_Feature_Not_Defined()
    {
        var service = CreateService();
        var act = () => service.SetValueAsync(new SetFeatureValueInput
        {
            Key = "Unknown.Feature",
            Value = "true"
        });

        await Should.ThrowAsync<UserFriendlyException>(act);
    }

    [Fact]
    public async Task DefinitionCrud_Should_Create_Update_And_Delete()
    {
        var service = CreateService();
        var created = await service.CreateDefinitionAsync(new FeatureDefinitionCreateInputVo
        {
            Key = "Portal.EnableChat",
            Name = "Enable Chat",
            DefaultValue = "true"
        });

        created.Id.ShouldNotBe(Guid.Empty);

        var updated = await service.UpdateDefinitionAsync(created.Id, new FeatureDefinitionUpdateInputVo
        {
            Key = "Portal.EnableChat",
            Name = "Enable Chat V2",
            Description = "new description",
            DefaultValue = "false"
        });
        updated.Name.ShouldBe("Enable Chat V2");

        await service.DeleteDefinitionAsync(created.Id);
        var found = await service.GetDefinitionAsync(created.Id);
        found.ShouldBeNull();
    }
}
