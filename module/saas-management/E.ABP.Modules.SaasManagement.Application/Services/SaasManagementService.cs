using E.ABP.Modules.SaasManagement.Application.Contracts.Dtos;
using E.ABP.Modules.SaasManagement.Application.Contracts.IServices;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.Domain.Repositories;
using E.ABP.Modules.SaasManagement.Domain.Shared.Enums;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.SaasManagement.Application.Services;

public class SaasManagementService : ApplicationService, ISaasManagementService
{
    private readonly ISaasPlanStore _planStore;
    private readonly ITenantSubscriptionStore _subscriptionStore;
    private readonly ITenantUsageStore _usageStore;
    private readonly ISaasBillingRecordStore _billingRecordStore;

    public SaasManagementService(
        ISaasPlanStore planStore,
        ITenantSubscriptionStore subscriptionStore,
        ITenantUsageStore usageStore,
        ISaasBillingRecordStore billingRecordStore)
    {
        _planStore = planStore;
        _subscriptionStore = subscriptionStore;
        _usageStore = usageStore;
        _billingRecordStore = billingRecordStore;
    }

    [HttpGet]
    [Route("saas-management/plans")]
    public async Task<IReadOnlyList<SaasPlanDto>> GetPlansAsync()
    {
        var items = await _planStore.GetListAsync();
        return items.Select(MapPlan).ToList();
    }

    [HttpPost]
    [Route("saas-management/plans/upsert")]
    public async Task<SaasPlanDto> UpsertPlanAsync([FromBody] UpsertSaasPlanInput input)
    {
        ValidatePlanInput(input);

        var existing = await _planStore.FindByCodeAsync(input.Code);
        var entity = existing ?? new SaasPlan
        {
            Id = Guid.NewGuid(),
            Code = input.Code.Trim()
        };

        entity.Name = input.Name.Trim();
        entity.Description = input.Description?.Trim() ?? string.Empty;
        entity.Price = input.Price;
        entity.Currency = string.IsNullOrWhiteSpace(input.Currency) ? "CNY" : input.Currency.Trim().ToUpperInvariant();
        entity.BillingCycle = string.IsNullOrWhiteSpace(input.BillingCycle) ? "Monthly" : input.BillingCycle.Trim();
        entity.MaxUsers = input.MaxUsers;
        entity.MaxStorageGb = input.MaxStorageGb;
        entity.MaxApiCalls = input.MaxApiCalls;
        entity.IsEnabled = input.IsEnabled;
        entity.LastModificationTime = DateTime.UtcNow;

        await _planStore.UpsertAsync(entity);
        return MapPlan(entity);
    }

    [HttpDelete]
    [Route("saas-management/plans")]
    public async Task<bool> DeletePlanAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new UserFriendlyException("Plan code cannot be empty.");
        }

        var subscriptions = await _subscriptionStore.GetListAsync();
        var hasBoundSubscriptions = subscriptions.Any(x => x.PlanCode.Equals(code, StringComparison.OrdinalIgnoreCase)
                                                           && x.Status is SubscriptionStatus.Active or SubscriptionStatus.Trialing or SubscriptionStatus.Suspended);
        if (hasBoundSubscriptions)
        {
            throw new UserFriendlyException("Plan is in use by tenant subscriptions.");
        }

        await _planStore.DeleteAsync(code);
        return true;
    }

    [HttpGet]
    [Route("saas-management/subscriptions")]
    public async Task<IReadOnlyList<TenantSubscriptionDto>> GetSubscriptionsAsync([FromQuery] SaasQueryInput input)
    {
        var items = await _subscriptionStore.GetListAsync(input.TenantId);
        return items.Select(MapSubscription).ToList();
    }

    [HttpPost]
    [Route("saas-management/subscriptions/upsert")]
    public async Task<TenantSubscriptionDto> UpsertSubscriptionAsync([FromBody] UpsertTenantSubscriptionInput input)
    {
        ValidateSubscriptionInput(input);

        var plan = await _planStore.FindByCodeAsync(input.PlanCode);
        if (plan is null || !plan.IsEnabled)
        {
            throw new UserFriendlyException($"Plan not found or disabled: {input.PlanCode}");
        }

        var existing = await _subscriptionStore.FindByTenantIdAsync(input.TenantId);
        var entity = existing ?? new TenantSubscription
        {
            Id = Guid.NewGuid(),
            TenantId = input.TenantId
        };

        var originalPlanCode = entity.PlanCode;
        var isCreate = string.IsNullOrWhiteSpace(entity.PlanCode);

        entity.PlanCode = input.PlanCode.Trim();
        entity.Status = input.Status;
        entity.StartTime = input.StartTime;
        entity.EndTime = input.EndTime;
        entity.AutoRenew = input.AutoRenew;
        entity.LastModificationTime = DateTime.UtcNow;

        await _subscriptionStore.UpsertAsync(entity);

        var action = isCreate ? "Subscribe" : (string.Equals(originalPlanCode, entity.PlanCode, StringComparison.OrdinalIgnoreCase) ? "Renew" : "PlanChange");
        await AddBillingRecordAsync(entity.TenantId, entity.PlanCode, plan.Price, plan.Currency, action, plan.BillingCycle);

        return MapSubscription(entity);
    }

    [HttpPost]
    [Route("saas-management/subscriptions/status")]
    public async Task<TenantSubscriptionDto> ChangeSubscriptionStatusAsync([FromBody] ChangeSubscriptionStatusInput input)
    {
        if (input.TenantId == Guid.Empty)
        {
            throw new UserFriendlyException("TenantId cannot be empty.");
        }

        var entity = await _subscriptionStore.FindByTenantIdAsync(input.TenantId);
        if (entity is null)
        {
            throw new UserFriendlyException("Tenant subscription not found.");
        }

        entity.Status = input.Status;
        entity.LastModificationTime = DateTime.UtcNow;

        await _subscriptionStore.UpsertAsync(entity);
        await AddBillingRecordAsync(entity.TenantId, entity.PlanCode, 0m, "CNY", $"Status:{input.Status}", "N/A");

        return MapSubscription(entity);
    }

    [HttpPost]
    [Route("saas-management/usages/report")]
    public async Task<TenantUsageDto> ReportUsageAsync([FromBody] ReportTenantUsageInput input)
    {
        if (input.TenantId == Guid.Empty)
        {
            throw new UserFriendlyException("TenantId cannot be empty.");
        }

        if (input.UsedUsers < 0 || input.UsedStorageGb < 0 || input.UsedApiCalls < 0)
        {
            throw new UserFriendlyException("Usage cannot be negative.");
        }

        var entity = new TenantUsage
        {
            TenantId = input.TenantId,
            UsedUsers = input.UsedUsers,
            UsedStorageGb = input.UsedStorageGb,
            UsedApiCalls = input.UsedApiCalls,
            LastReportTime = DateTime.UtcNow
        };

        await _usageStore.UpsertAsync(entity);
        return MapUsage(entity);
    }

    [HttpGet]
    [Route("saas-management/usages/quota/{tenantId}")]
    public async Task<SaasQuotaStatusDto> GetQuotaStatusAsync(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new UserFriendlyException("TenantId cannot be empty.");
        }

        var subscription = await _subscriptionStore.FindByTenantIdAsync(tenantId);
        if (subscription is null)
        {
            throw new UserFriendlyException("Tenant subscription not found.");
        }

        var plan = await _planStore.FindByCodeAsync(subscription.PlanCode);
        if (plan is null)
        {
            throw new UserFriendlyException($"Plan not found: {subscription.PlanCode}");
        }

        var usage = await _usageStore.FindByTenantIdAsync(tenantId) ?? new TenantUsage { TenantId = tenantId };

        return new SaasQuotaStatusDto
        {
            TenantId = tenantId,
            PlanCode = plan.Code,
            MaxUsers = plan.MaxUsers,
            UsedUsers = usage.UsedUsers,
            IsUsersExceeded = usage.UsedUsers > plan.MaxUsers,
            MaxStorageGb = plan.MaxStorageGb,
            UsedStorageGb = usage.UsedStorageGb,
            IsStorageExceeded = usage.UsedStorageGb > plan.MaxStorageGb,
            MaxApiCalls = plan.MaxApiCalls,
            UsedApiCalls = usage.UsedApiCalls,
            IsApiCallsExceeded = usage.UsedApiCalls > plan.MaxApiCalls
        };
    }

    [HttpGet]
    [Route("saas-management/billing-records")]
    public async Task<IReadOnlyList<SaasBillingRecordDto>> GetBillingRecordsAsync([FromQuery] SaasQueryInput input)
    {
        var items = await _billingRecordStore.GetListAsync(input.TenantId);
        return items.Select(MapBilling).ToList();
    }

    private async Task AddBillingRecordAsync(Guid tenantId, string planCode, decimal amount, string currency, string action, string billingPeriod)
    {
        var record = new SaasBillingRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PlanCode = planCode,
            Amount = amount,
            Currency = string.IsNullOrWhiteSpace(currency) ? "CNY" : currency,
            Action = action,
            BillingPeriod = billingPeriod,
            CreationTime = DateTime.UtcNow
        };

        await _billingRecordStore.AddAsync(record);
    }

    private static void ValidatePlanInput(UpsertSaasPlanInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Code))
        {
            throw new UserFriendlyException("Plan code cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.Name))
        {
            throw new UserFriendlyException("Plan name cannot be empty.");
        }

        if (input.Price < 0)
        {
            throw new UserFriendlyException("Plan price cannot be negative.");
        }

        if (input.MaxUsers <= 0 || input.MaxStorageGb <= 0 || input.MaxApiCalls <= 0)
        {
            throw new UserFriendlyException("Plan quotas must be greater than zero.");
        }
    }

    private static void ValidateSubscriptionInput(UpsertTenantSubscriptionInput input)
    {
        if (input.TenantId == Guid.Empty)
        {
            throw new UserFriendlyException("TenantId cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.PlanCode))
        {
            throw new UserFriendlyException("PlanCode cannot be empty.");
        }

        if (input.EndTime.HasValue && input.EndTime.Value <= input.StartTime)
        {
            throw new UserFriendlyException("EndTime must be later than StartTime.");
        }
    }

    private static SaasPlanDto MapPlan(SaasPlan entity)
    {
        return new SaasPlanDto
        {
            Id = entity.Id,
            Code = entity.Code,
            Name = entity.Name,
            Description = entity.Description,
            Price = entity.Price,
            Currency = entity.Currency,
            BillingCycle = entity.BillingCycle,
            MaxUsers = entity.MaxUsers,
            MaxStorageGb = entity.MaxStorageGb,
            MaxApiCalls = entity.MaxApiCalls,
            IsEnabled = entity.IsEnabled,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static TenantSubscriptionDto MapSubscription(TenantSubscription entity)
    {
        return new TenantSubscriptionDto
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            PlanCode = entity.PlanCode,
            Status = entity.Status,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            AutoRenew = entity.AutoRenew,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static TenantUsageDto MapUsage(TenantUsage entity)
    {
        return new TenantUsageDto
        {
            TenantId = entity.TenantId,
            UsedUsers = entity.UsedUsers,
            UsedStorageGb = entity.UsedStorageGb,
            UsedApiCalls = entity.UsedApiCalls,
            LastReportTime = entity.LastReportTime
        };
    }

    private static SaasBillingRecordDto MapBilling(SaasBillingRecord entity)
    {
        return new SaasBillingRecordDto
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            PlanCode = entity.PlanCode,
            Action = entity.Action,
            Amount = entity.Amount,
            Currency = entity.Currency,
            BillingPeriod = entity.BillingPeriod,
            CreationTime = entity.CreationTime
        };
    }
}
