using E.ABP.Modules.SettingManagement.Domain.Models;
using E.ABP.Modules.SettingManagement.Domain.Repositories;
using E.ABP.Framework.Settings;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using E.ABP.Modules.SettingManagement.SqlSugarCore.DataSeeds;
using NSubstitute;
using Shouldly;
using Volo.Abp.Data;
using DomainSettingDefinition = E.ABP.Modules.SettingManagement.Domain.Models.SettingDefinition;

namespace E.ABP.Modules.SettingManagement.Application.Test;

public class SettingDefinitionDataSeedTests
{
    [Fact]
    public async Task SeedAsync_Should_Insert_Group_And_Global_Definitions_When_Not_Exists()
    {
        var descriptorProvider = Substitute.For<ISettingDefinitionDescriptorProvider>();
        var groupStore = Substitute.For<ISettingGroupStore>();
        var settingStore = Substitute.For<ISettingStore>();
        var seed = new SettingDefinitionDataSeed(descriptorProvider, groupStore, settingStore);

        descriptorProvider.GetGroups().Returns(new List<SettingGroupDefinitionDescriptor>
        {
            new()
            {
                GroupKey = "dingtalk",
                GroupName = "钉钉通知",
                Sort = 10,
                Settings =
                {
                    new SettingDefinitionDescriptor
                    {
                        SettingKey = "DingTalk:WebhookUrl",
                        SettingName = "Webhook",
                        SettingType = "string",
                        SeedValue = string.Empty,
                        DefaultValue = string.Empty,
                        AllowedScopes = "Global",
                        OrderNum = 10
                    }
                }
            }
        });

        groupStore.GetListAsync().Returns(new List<SettingGroup>());
        groupStore.InsertAsync(Arg.Any<SettingGroup>())
            .Returns(x => x.Arg<SettingGroup>());
        settingStore.FindByKeyAsync("DingTalk:WebhookUrl", SettingScope.Global, null)
            .Returns((DomainSettingDefinition?)null);

        await seed.SeedAsync(new DataSeedContext());

        await groupStore.Received(1).InsertAsync(Arg.Is<SettingGroup>(x =>
            x.GroupKey == "dingtalk" && x.GroupName == "钉钉通知"));

        await settingStore.Received(1).InsertAsync(Arg.Is<DomainSettingDefinition>(x =>
            x.SettingKey == "DingTalk:WebhookUrl"
            && x.Scope == SettingScope.Global
            && x.ScopeKey == null
            && x.GroupId != Guid.Empty));
    }

    [Fact]
    public async Task SeedAsync_Should_Not_Overwrite_Existing_Setting_Value()
    {
        var descriptorProvider = Substitute.For<ISettingDefinitionDescriptorProvider>();
        var groupStore = Substitute.For<ISettingGroupStore>();
        var settingStore = Substitute.For<ISettingStore>();
        var seed = new SettingDefinitionDataSeed(descriptorProvider, groupStore, settingStore);

        var groupId = Guid.NewGuid();
        descriptorProvider.GetGroups().Returns(new List<SettingGroupDefinitionDescriptor>
        {
            new()
            {
                GroupKey = "smtp",
                GroupName = "SMTP 配置",
                Sort = 20,
                Settings =
                {
                    new SettingDefinitionDescriptor
                    {
                        SettingKey = "Email:Password",
                        SettingName = "SMTP密码",
                        SettingType = "password",
                        SeedValue = string.Empty,
                        DefaultValue = string.Empty,
                        AllowedScopes = "Tenant",
                        IsSensitive = true,
                        OrderNum = 70
                    }
                }
            }
        });

        groupStore.GetListAsync().Returns(new List<SettingGroup>
        {
            new()
            {
                Id = groupId,
                GroupKey = "smtp",
                GroupName = "SMTP 配置",
                Sort = 20
            }
        });

        var existing = new DomainSettingDefinition
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SettingName = "old-name",
            SettingKey = "Email:Password",
            SettingValue = "already-configured",
            SettingType = "text",
            Scope = SettingScope.Global,
            ScopeKey = null,
            IsSensitive = false
        };
        settingStore.FindByKeyAsync("Email:Password", SettingScope.Global, null).Returns(existing);
        settingStore.UpdateAsync(Arg.Any<DomainSettingDefinition>())
            .Returns(x => x.Arg<DomainSettingDefinition>());

        await seed.SeedAsync(new DataSeedContext());

        await settingStore.DidNotReceive().InsertAsync(Arg.Any<DomainSettingDefinition>());
        await settingStore.Received(1).UpdateAsync(Arg.Is<DomainSettingDefinition>(x =>
            x.Id == existing.Id
            && x.SettingValue == "already-configured"
            && x.IsSensitive));
    }
}
