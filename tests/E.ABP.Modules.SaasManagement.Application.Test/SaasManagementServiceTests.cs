using E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SaasManagement.Application.Services;
using E.ABP.Modules.SaasManagement.Domain.Shared.Enums;
using Shouldly;

namespace E.ABP.Modules.SaasManagement.Application.Test;

public class SaasManagementServiceTests
{
    private static SaasManagementService CreateService()
    {
        return new SaasManagementService(
            new InMemorySaasPlanStore(),
            new InMemoryTenantSubscriptionStore(),
            new InMemoryTenantUsageStore(),
            new InMemorySaasBillingRecordStore());
    }

    [Fact]
    public async Task UpsertPlanAsync_Should_Create_And_List_Plan()
    {
        var service = CreateService();

        await service.UpsertPlanAsync(new UpsertSaasPlanInput
        {
            Code = "pro",
            Name = "Pro",
            Price = 199,
            MaxUsers = 50,
            MaxStorageGb = 200,
            MaxApiCalls = 500000
        });

        var plans = await service.GetPlansAsync();
        plans.Any(x => x.Code == "pro" && x.Name == "Pro").ShouldBeTrue();
    }

    [Fact]
    public async Task UpsertSubscriptionAsync_Should_Throw_When_Plan_Not_Found()
    {
        var service = CreateService();

        await Should.ThrowAsync<UserFriendlyException>(() =>
            service.UpsertSubscriptionAsync(new UpsertTenantSubscriptionInput
            {
                TenantId = Guid.NewGuid(),
                PlanCode = "missing"
            }));
    }

    [Fact]
    public async Task DeletePlanAsync_Should_Throw_When_Plan_In_Use()
    {
        var service = CreateService();
        var tenantId = Guid.NewGuid();

        await service.UpsertPlanAsync(new UpsertSaasPlanInput
        {
            Code = "basic",
            Name = "Basic",
            Price = 99,
            MaxUsers = 20,
            MaxStorageGb = 50,
            MaxApiCalls = 100000
        });

        await service.UpsertSubscriptionAsync(new UpsertTenantSubscriptionInput
        {
            TenantId = tenantId,
            PlanCode = "basic",
            Status = SubscriptionStatus.Active
        });

        await Should.ThrowAsync<UserFriendlyException>(() => service.DeletePlanAsync("basic"));
    }

    [Fact]
    public async Task DeletePlanAsync_Should_Return_True_When_Plan_Is_Not_In_Use()
    {
        var service = CreateService();

        await service.UpsertPlanAsync(new UpsertSaasPlanInput
        {
            Code = "free",
            Name = "Free",
            Price = 0,
            MaxUsers = 3,
            MaxStorageGb = 1,
            MaxApiCalls = 1000
        });

        var deleted = await service.DeletePlanAsync("free");
        deleted.ShouldBeTrue();
    }

    [Fact]
    public async Task ReportUsageAndQuotaStatus_Should_Calculate_Exceeded()
    {
        var service = CreateService();
        var tenantId = Guid.NewGuid();

        await service.UpsertPlanAsync(new UpsertSaasPlanInput
        {
            Code = "starter",
            Name = "Starter",
            Price = 19,
            MaxUsers = 5,
            MaxStorageGb = 5,
            MaxApiCalls = 1000
        });

        await service.UpsertSubscriptionAsync(new UpsertTenantSubscriptionInput
        {
            TenantId = tenantId,
            PlanCode = "starter",
            Status = SubscriptionStatus.Active
        });

        await service.ReportUsageAsync(new ReportTenantUsageInput
        {
            TenantId = tenantId,
            UsedUsers = 6,
            UsedStorageGb = 3,
            UsedApiCalls = 1001
        });

        var quota = await service.GetQuotaStatusAsync(tenantId);
        quota.IsUsersExceeded.ShouldBeTrue();
        quota.IsStorageExceeded.ShouldBeFalse();
        quota.IsApiCallsExceeded.ShouldBeTrue();
    }

    [Fact]
    public async Task ChangeSubscriptionStatusAsync_Should_Update_Status()
    {
        var service = CreateService();
        var tenantId = Guid.NewGuid();

        await service.UpsertPlanAsync(new UpsertSaasPlanInput
        {
            Code = "enterprise",
            Name = "Enterprise",
            Price = 999,
            MaxUsers = 500,
            MaxStorageGb = 2048,
            MaxApiCalls = 10000000
        });

        await service.UpsertSubscriptionAsync(new UpsertTenantSubscriptionInput
        {
            TenantId = tenantId,
            PlanCode = "enterprise",
            Status = SubscriptionStatus.Active
        });

        var updated = await service.ChangeSubscriptionStatusAsync(new ChangeSubscriptionStatusInput
        {
            TenantId = tenantId,
            Status = SubscriptionStatus.Suspended
        });

        updated.Status.ShouldBe(SubscriptionStatus.Suspended);
    }

    [Fact]
    public async Task UpsertSubscriptionAsync_Should_Generate_Billing_Record()
    {
        var service = CreateService();
        var tenantId = Guid.NewGuid();

        await service.UpsertPlanAsync(new UpsertSaasPlanInput
        {
            Code = "team",
            Name = "Team",
            Price = 399,
            MaxUsers = 100,
            MaxStorageGb = 300,
            MaxApiCalls = 1500000
        });

        await service.UpsertSubscriptionAsync(new UpsertTenantSubscriptionInput
        {
            TenantId = tenantId,
            PlanCode = "team",
            Status = SubscriptionStatus.Active
        });

        var records = await service.GetBillingRecordsAsync(new SaasQueryInput { TenantId = tenantId });
        records.Count.ShouldBeGreaterThan(0);
        records[0].Action.ShouldBe("Subscribe");
    }
}
