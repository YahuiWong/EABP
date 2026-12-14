using E.ABP.Framework.EventBus;
using E.ABP.Modules.SettingManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SettingManagement.Application.Services;
using E.ABP.Modules.SettingManagement.Domain.Models;
using E.ABP.Modules.SettingManagement.Domain.Repositories;
using E.ABP.Modules.SettingManagement.Domain.Shared.Enums;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using NSubstitute;
using Shouldly;
using Volo.Abp;

namespace E.ABP.Modules.SettingManagement.Application.Test;

public class SettingManagementServiceTests
{
    [Fact]
    public async Task GetGroupSettingsAsync_Should_Resolve_Tenant_Then_Global()
    {
        var (service, settingStore, groupStore, _, _, _, _) = BuildService();

        var groupId = Guid.NewGuid();
        var group = new SettingGroup
        {
            Id = groupId,
            GroupName = "系统",
            GroupKey = "system",
            Sort = 1
        };

        var globalSiteName = new SettingDefinition
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SettingName = "站点名称",
            SettingKey = "site.name",
            SettingValue = "EABP",
            Scope = SettingScope.Global,
            IsInherited = true
        };

        var globalTitle = new SettingDefinition
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SettingName = "门户标题",
            SettingKey = "portal.title",
            SettingValue = "Portal",
            Scope = SettingScope.Global,
            IsInherited = true
        };

        var tenantTitle = new SettingDefinition
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SettingName = "门户标题",
            SettingKey = "portal.title",
            SettingValue = "Portal-Tenant",
            Scope = SettingScope.Tenant,
            ScopeKey = "tenant-a",
            IsInherited = true
        };

        groupStore.FindByIdAsync(groupId).Returns(group);
        settingStore.GetListAsync(null, null, groupId, SettingScope.Global, null, 0, int.MaxValue)
            .Returns(new List<SettingDefinition> { globalSiteName, globalTitle });

        settingStore.FindByKeyAsync(Arg.Any<string>(), Arg.Any<SettingScope>(), Arg.Any<string?>())
            .Returns(callInfo =>
            {
                var key = callInfo.ArgAt<string>(0);
                var scope = callInfo.ArgAt<SettingScope>(1);
                var scopeKey = callInfo.ArgAt<string?>(2);

                if (scope == SettingScope.Global && string.Equals(key, "site.name", StringComparison.OrdinalIgnoreCase))
                {
                    return globalSiteName;
                }

                if (scope == SettingScope.Global && string.Equals(key, "portal.title", StringComparison.OrdinalIgnoreCase))
                {
                    return globalTitle;
                }

                if (scope == SettingScope.Tenant
                    && string.Equals(scopeKey, "tenant-a", StringComparison.Ordinal)
                    && string.Equals(key, "portal.title", StringComparison.OrdinalIgnoreCase))
                {
                    return tenantTitle;
                }

                return null;
            });

        var result = await service.GetGroupSettingsAsync(groupId, new SettingGroupResolveInputVo
        {
            Scope = SettingScope.Tenant,
            ScopeKey = "tenant-a"
        });

        result.Items.Count.ShouldBe(2);

        var site = result.Items.First(x => x.SettingKey == "site.name");
        site.EffectiveValue.ShouldBe("EABP");
        site.ValueSource.ShouldBe(SettingValueSource.Global);

        var title = result.Items.First(x => x.SettingKey == "portal.title");
        title.EffectiveValue.ShouldBe("Portal-Tenant");
        title.ValueSource.ShouldBe(SettingValueSource.Tenant);
    }

    [Fact]
    public async Task GetGroupSettingsAsync_Should_Mask_Sensitive_Value_When_IncludeSensitive_False()
    {
        var (service, settingStore, groupStore, encryption, _, _, _) = BuildService();

        var groupId = Guid.NewGuid();
        var group = new SettingGroup
        {
            Id = groupId,
            GroupName = "邮件",
            GroupKey = "email"
        };

        var definition = new SettingDefinition
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SettingName = "SMTP 密码",
            SettingKey = "email.smtp.password",
            SettingValue = "cipher-value",
            Scope = SettingScope.Global,
            IsSensitive = true
        };

        encryption.Decrypt("cipher-value").Returns("plain-secret");

        groupStore.FindByIdAsync(groupId).Returns(group);
        settingStore.GetListAsync(null, null, groupId, SettingScope.Global, null, 0, int.MaxValue)
            .Returns(new List<SettingDefinition> { definition });
        settingStore.FindByKeyAsync("email.smtp.password", SettingScope.Global, null).Returns(definition);

        var result = await service.GetGroupSettingsAsync(groupId, new SettingGroupResolveInputVo
        {
            Scope = SettingScope.Global,
            IncludeSensitive = false
        });

        result.Items.Count.ShouldBe(1);
        result.Items[0].EffectiveValue.ShouldBe("******");
        result.Items[0].IsValueMasked.ShouldBeTrue();
    }

    [Fact]
    public async Task GetGroupSettingsAsync_Should_Handle_Empty_Sensitive_Seed_Value()
    {
        var (service, settingStore, groupStore, _, _, _, _) = BuildService();

        var groupId = Guid.NewGuid();
        var group = new SettingGroup
        {
            Id = groupId,
            GroupName = "SMTP",
            GroupKey = "smtp"
        };

        var definition = new SettingDefinition
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SettingName = "SMTP 密码",
            SettingKey = "Email:Password",
            SettingValue = string.Empty,
            Scope = SettingScope.Global,
            IsSensitive = true
        };

        groupStore.FindByIdAsync(groupId).Returns(group);
        settingStore.GetListAsync(null, null, groupId, SettingScope.Global, null, 0, int.MaxValue)
            .Returns(new List<SettingDefinition> { definition });
        settingStore.FindByKeyAsync("Email:Password", SettingScope.Global, null).Returns(definition);

        var result = await service.GetGroupSettingsAsync(groupId, new SettingGroupResolveInputVo
        {
            Scope = SettingScope.Global,
            IncludeSensitive = true
        });

        result.Items.Count.ShouldBe(1);
        result.Items[0].EffectiveValue.ShouldBe(string.Empty);
        result.Items[0].ValueSource.ShouldBe(SettingValueSource.Global);
    }

    [Fact]
    public async Task BatchSetGroupValuesAsync_Should_Create_Override_Record()
    {
        var (service, settingStore, groupStore, encryption, _, cacheVersion, eventPublisher) = BuildService();

        var groupId = Guid.NewGuid();
        var definition = new SettingDefinition
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SettingName = "站点标题",
            SettingKey = "site.title",
            SettingValue = "Global",
            Scope = SettingScope.Global,
            IsSensitive = false,
            IsInherited = true
        };

        groupStore.FindByIdAsync(groupId).Returns(new SettingGroup { Id = groupId, GroupName = "系统", GroupKey = "system" });
        settingStore.FindByKeyAsync("site.title", SettingScope.Global, null).Returns(definition);
        settingStore.FindByKeyAsync("site.title", SettingScope.Tenant, "tenant-a").Returns((SettingDefinition?)null);
        cacheVersion.BumpAsync(Arg.Any<CancellationToken>()).Returns("v2");

        var result = await service.BatchSetGroupValuesAsync(groupId, new SettingGroupBatchSetInputVo
        {
            Scope = SettingScope.Tenant,
            ScopeKey = "tenant-a",
            Items = new List<SettingBatchValueInputVo>
            {
                new() { SettingKey = "site.title", SettingValue = "Tenant-A" }
            }
        });

        result.AffectedCount.ShouldBe(1);
        await settingStore.Received(1).InsertAsync(Arg.Is<SettingDefinition>(x =>
            x.SettingKey == "site.title"
            && x.Scope == SettingScope.Tenant
            && x.ScopeKey == "tenant-a"
            && x.SettingValue == "Tenant-A"));

        await cacheVersion.Received(1).BumpAsync(Arg.Any<CancellationToken>());
        await eventPublisher.Received(1).PublishAsync(Arg.Any<E.ABP.Modules.SettingManagement.Domain.Shared.Events.SettingChangedEto>(),
            Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BatchResetGroupValuesAsync_Should_Delete_Override_Record()
    {
        var (service, settingStore, groupStore, _, _, cacheVersion, _) = BuildService();

        var groupId = Guid.NewGuid();
        var definition = new SettingDefinition
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SettingName = "站点标题",
            SettingKey = "site.title",
            SettingValue = "Global",
            Scope = SettingScope.Global,
            IsInherited = true
        };

        var overrideRow = new SettingDefinition
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SettingName = "站点标题",
            SettingKey = "site.title",
            SettingValue = "Tenant-A",
            Scope = SettingScope.Tenant,
            ScopeKey = "tenant-a"
        };

        groupStore.FindByIdAsync(groupId).Returns(new SettingGroup { Id = groupId, GroupName = "系统", GroupKey = "system" });
        settingStore.FindByKeyAsync("site.title", SettingScope.Global, null).Returns(definition);
        settingStore.FindByKeyAsync("site.title", SettingScope.Tenant, "tenant-a").Returns(overrideRow);
        cacheVersion.BumpAsync(Arg.Any<CancellationToken>()).Returns("v3");

        var result = await service.BatchResetGroupValuesAsync(groupId, new SettingGroupBatchResetInputVo
        {
            Scope = SettingScope.Tenant,
            ScopeKey = "tenant-a",
            SettingKeys = new List<string> { "site.title" }
        });

        result.AffectedCount.ShouldBe(1);
        await settingStore.Received(1).DeleteAsync(overrideRow.Id);
    }

    [Fact]
    public async Task CreateAsync_Should_Throw_When_Group_Not_Found()
    {
        var (service, _, groupStore, _, _, _, _) = BuildService();

        groupStore.FindByIdAsync(Arg.Any<Guid>()).Returns((SettingGroup?)null);

        var act = () => service.CreateAsync(new SettingCreateInputVo
        {
            GroupId = Guid.NewGuid(),
            SettingName = "n1",
            SettingKey = "k1",
            SettingValue = "v1",
            Scope = SettingScope.Global
        });

        await Should.ThrowAsync<UserFriendlyException>(act);
    }

    [Fact]
    public async Task GetListAsync_Should_Mask_Sensitive_Value()
    {
        var (service, store, groupStore, encryption, _, _, _) = BuildService();

        var groupId = Guid.NewGuid();
        store.GetCountAsync("key", "name", groupId, SettingScope.Global, null).Returns(1);
        store.GetListAsync("key", "name", groupId, SettingScope.Global, null, 0, 10).Returns(new List<SettingDefinition>
        {
            new()
            {
                Id = Guid.NewGuid(),
                GroupId = groupId,
                SettingName = "name",
                SettingKey = "key",
                SettingValue = "cipher",
                Scope = SettingScope.Global,
                IsSensitive = true
            }
        });

        groupStore.GetListAsync().Returns(new List<SettingGroup>
        {
            new()
            {
                Id = groupId,
                GroupName = "基础",
                GroupKey = "base"
            }
        });
        groupStore.FindByIdAsync(groupId).Returns(new SettingGroup
        {
            Id = groupId,
            GroupName = "基础",
            GroupKey = "base"
        });

        encryption.Decrypt("cipher").Returns("plain");

        var result = await service.GetListAsync(new SettingGetListInputVo
        {
            GroupId = groupId,
            SettingKey = "key",
            SettingName = "name",
            Scope = SettingScope.Global,
            SkipCount = 1,
            MaxResultCount = 10
        });

        result.TotalCount.ShouldBe(1);
        result.Items.Count.ShouldBe(1);
        result.Items[0].SettingValue.ShouldBe("******");
    }

    private static (
        SettingManagementService Service,
        ISettingStore SettingStore,
        ISettingGroupStore GroupStore,
        ISettingValueEncryptionService Encryption,
        IDistributedCache Cache,
        ISettingCacheVersionProvider CacheVersion,
        IEabpEventPublisher EventPublisher) BuildService()
    {
        var store = Substitute.For<ISettingStore>();
        var groupStore = Substitute.For<ISettingGroupStore>();
        var encryption = Substitute.For<ISettingValueEncryptionService>();
        var cache = Substitute.For<IDistributedCache>();
        var cacheVersion = Substitute.For<ISettingCacheVersionProvider>();
        var eventPublisher = Substitute.For<IEabpEventPublisher>();

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Settings:site.name"] = "Config-Site"
            })
            .Build();

        var service = new SettingManagementService(
            store,
            groupStore,
            encryption,
            cache,
            cacheVersion,
            eventPublisher,
            config);

        return (service, store, groupStore, encryption, cache, cacheVersion, eventPublisher);
    }
}
