using System.Security.Cryptography;
using System.Text;
using E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;
using E.ABP.Modules.PaymentManagement.Application.Contracts.IServices;
using E.ABP.Modules.PaymentManagement.Application.Options;
using E.ABP.Modules.PaymentManagement.Domain.Models;
using E.ABP.Modules.PaymentManagement.Domain.Repositories;
using E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.PaymentManagement.Application.Services;

public class PaymentManagementService : ApplicationService, IPaymentManagementService
{
    private readonly IPaymentPlanStore _planStore;
    private readonly IPaymentRequestStore _requestStore;
    private readonly IPaymentWebhookLogStore _webhookLogStore;
    private readonly PaymentWebhookValidationOptions _webhookValidationOptions;

    public PaymentManagementService(
        IPaymentPlanStore planStore,
        IPaymentRequestStore requestStore,
        IPaymentWebhookLogStore webhookLogStore,
        IOptions<PaymentWebhookValidationOptions> webhookValidationOptions)
    {
        _planStore = planStore;
        _requestStore = requestStore;
        _webhookLogStore = webhookLogStore;
        _webhookValidationOptions = webhookValidationOptions.Value;
    }

    [HttpGet]
    [Route("payment-management/plans")]
    public async Task<IReadOnlyList<PaymentPlanDto>> GetPlansAsync(bool? isEnabled = null)
    {
        var items = await _planStore.GetListAsync(isEnabled);
        return items.Select(MapPlan).ToList();
    }

    [HttpPost]
    [Route("payment-management/plans/upsert")]
    public async Task<PaymentPlanDto> UpsertPlanAsync([FromBody] UpsertPaymentPlanInput input)
    {
        ValidatePlanInput(input);

        var existing = await _planStore.FindByCodeAsync(input.Code.Trim());
        var entity = existing ?? new PaymentPlan
        {
            Id = input.Id ?? Guid.NewGuid(),
            Code = input.Code.Trim(),
            CreationTime = DateTime.UtcNow
        };

        if (existing is not null && input.Id.HasValue && existing.Id != input.Id.Value)
        {
            throw new UserFriendlyException($"Payment plan code already exists: {input.Code}");
        }

        entity.Name = input.Name.Trim();
        entity.Amount = input.Amount;
        entity.Currency = NormalizeCurrency(input.Currency);
        entity.BillingCycle = NormalizeBillingCycle(input.BillingCycle);
        entity.IsEnabled = input.IsEnabled;
        entity.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        entity.LastModificationTime = DateTime.UtcNow;

        await _planStore.UpsertAsync(entity);
        return MapPlan(entity);
    }

    [HttpDelete]
    [Route("payment-management/plans/{id}")]
    public async Task<bool> DeletePlanAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new UserFriendlyException("Plan id cannot be empty.");
        }

        await _planStore.DeleteAsync(id);
        return true;
    }

    [HttpPost]
    [Route("payment-management/requests")]
    public async Task<PaymentRequestDto> CreateRequestAsync([FromBody] CreatePaymentRequestInput input)
    {
        ValidateCreateRequestInput(input);

        var plan = await _planStore.FindByCodeAsync(input.PlanCode.Trim());
        if (plan is null || !plan.IsEnabled)
        {
            throw new UserFriendlyException($"Payment plan not found or disabled: {input.PlanCode}");
        }

        var amount = input.Amount ?? plan.Amount;
        if (amount <= 0)
        {
            throw new UserFriendlyException("Payment amount must be greater than zero.");
        }

        var entity = new PaymentRequest
        {
            Id = Guid.NewGuid(),
            OrderNo = GenerateOrderNo(),
            TenantId = input.TenantId,
            UserId = input.UserId,
            PlanCode = plan.Code,
            Amount = amount,
            Currency = string.IsNullOrWhiteSpace(input.Currency) ? plan.Currency : NormalizeCurrency(input.Currency),
            Provider = string.IsNullOrWhiteSpace(input.Provider) ? "Mock" : input.Provider.Trim(),
            Status = PaymentRequestStatus.Pending,
            CreationTime = DateTime.UtcNow,
            LastModificationTime = DateTime.UtcNow
        };

        await _requestStore.UpsertAsync(entity);
        return MapRequest(entity);
    }

    [HttpGet]
    [Route("payment-management/requests")]
    public async Task<IReadOnlyList<PaymentRequestDto>> GetRequestsAsync([FromQuery] PaymentRequestQueryInput input)
    {
        var items = await _requestStore.GetListAsync(input.TenantId, input.UserId, input.Status, input.Keyword);
        return items.Select(MapRequest).ToList();
    }

    [HttpGet]
    [Route("payment-management/requests/{id}")]
    public async Task<PaymentRequestDto?> GetRequestAsync(Guid id)
    {
        var entity = await _requestStore.FindByIdAsync(id);
        return entity is null ? null : MapRequest(entity);
    }

    [HttpPost]
    [Route("payment-management/requests/mark-paid")]
    public async Task<PaymentRequestDto> MarkAsPaidAsync([FromBody] ChangePaymentRequestStatusInput input)
    {
        var entity = await GetRequestOrThrowAsync(input.PaymentRequestId);

        if (entity.Status is PaymentRequestStatus.Cancelled or PaymentRequestStatus.Refunded)
        {
            throw new UserFriendlyException("Cancelled or refunded request cannot be marked as paid.");
        }

        entity.Status = PaymentRequestStatus.Paid;
        entity.ExternalTradeNo = NormalizeOptional(input.ExternalTradeNo);
        entity.FailReason = null;
        entity.PaidTime = DateTime.UtcNow;
        entity.LastModificationTime = DateTime.UtcNow;

        await _requestStore.UpsertAsync(entity);
        return MapRequest(entity);
    }

    [HttpPost]
    [Route("payment-management/requests/mark-failed")]
    public async Task<PaymentRequestDto> MarkAsFailedAsync([FromBody] ChangePaymentRequestStatusInput input)
    {
        var entity = await GetRequestOrThrowAsync(input.PaymentRequestId);

        if (entity.Status == PaymentRequestStatus.Paid)
        {
            throw new UserFriendlyException("Paid request cannot be marked as failed.");
        }

        entity.Status = PaymentRequestStatus.Failed;
        entity.ExternalTradeNo = NormalizeOptional(input.ExternalTradeNo);
        entity.FailReason = NormalizeOptional(input.Reason) ?? "Payment failed";
        entity.PaidTime = null;
        entity.LastModificationTime = DateTime.UtcNow;

        await _requestStore.UpsertAsync(entity);
        return MapRequest(entity);
    }

    [HttpPost]
    [Route("payment-management/requests/{paymentRequestId}/cancel")]
    public async Task<PaymentRequestDto> CancelRequestAsync(Guid paymentRequestId)
    {
        var entity = await GetRequestOrThrowAsync(paymentRequestId);
        if (entity.Status == PaymentRequestStatus.Paid)
        {
            throw new UserFriendlyException("Paid request cannot be cancelled.");
        }

        entity.Status = PaymentRequestStatus.Cancelled;
        entity.LastModificationTime = DateTime.UtcNow;

        await _requestStore.UpsertAsync(entity);
        return MapRequest(entity);
    }

    [HttpPost]
    [Route("payment-management/webhooks/handle")]
    public async Task<PaymentWebhookLogDto> HandleWebhookAsync([FromBody] HandlePaymentWebhookInput input)
    {
        ValidateWebhookInput(input);
        var providerValidationOptions = ResolveProviderValidationOptions(input.Provider.Trim());
        ValidateWebhookSignature(input, providerValidationOptions);

        var existing = await _webhookLogStore.FindByProviderEventTradeNoAsync(
            input.Provider.Trim(),
            input.EventName.Trim(),
            NormalizeOptional(input.ExternalTradeNo));

        if (existing is not null)
        {
            return MapWebhook(existing);
        }

        var log = new PaymentWebhookLog
        {
            Id = Guid.NewGuid(),
            Provider = input.Provider.Trim(),
            EventName = input.EventName.Trim(),
            ExternalTradeNo = NormalizeOptional(input.ExternalTradeNo),
            Signature = NormalizeOptional(input.Signature),
            Timestamp = NormalizeOptional(input.Timestamp),
            IsSignatureValid = true,
            Payload = input.Payload.Trim(),
            IsHandled = true,
            ResultMessage = NormalizeOptional(input.Message),
            CreationTime = DateTime.UtcNow
        };

        if (!string.IsNullOrWhiteSpace(input.OrderNo))
        {
            var request = await _requestStore.FindByOrderNoAsync(input.OrderNo.Trim());
            if (request is not null)
            {
                request.ExternalTradeNo = NormalizeOptional(input.ExternalTradeNo) ?? request.ExternalTradeNo;
                request.CallbackPayload = input.Payload.Trim();
                request.Status = input.IsSuccess ? PaymentRequestStatus.Paid : PaymentRequestStatus.Failed;
                request.FailReason = input.IsSuccess ? null : NormalizeOptional(input.Message) ?? "Payment callback marked failed";
                request.PaidTime = input.IsSuccess ? DateTime.UtcNow : null;
                request.LastModificationTime = DateTime.UtcNow;
                await _requestStore.UpsertAsync(request);
            }
        }

        await _webhookLogStore.AddAsync(log);
        return MapWebhook(log);
    }

    [HttpGet]
    [Route("payment-management/webhooks")]
    public async Task<IReadOnlyList<PaymentWebhookLogDto>> GetWebhookLogsAsync(string? provider = null)
    {
        var items = await _webhookLogStore.GetListAsync(provider);
        return items.Select(MapWebhook).ToList();
    }

    private async Task<PaymentRequest> GetRequestOrThrowAsync(Guid requestId)
    {
        if (requestId == Guid.Empty)
        {
            throw new UserFriendlyException("Payment request id cannot be empty.");
        }

        var entity = await _requestStore.FindByIdAsync(requestId);
        if (entity is null)
        {
            throw new UserFriendlyException($"Payment request not found: {requestId}");
        }

        return entity;
    }

    private static void ValidatePlanInput(UpsertPaymentPlanInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Code))
        {
            throw new UserFriendlyException("Plan code cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.Name))
        {
            throw new UserFriendlyException("Plan name cannot be empty.");
        }

        if (input.Amount <= 0)
        {
            throw new UserFriendlyException("Plan amount must be greater than zero.");
        }
    }

    private static void ValidateCreateRequestInput(CreatePaymentRequestInput input)
    {
        if (string.IsNullOrWhiteSpace(input.PlanCode))
        {
            throw new UserFriendlyException("PlanCode cannot be empty.");
        }

        if (input.Amount.HasValue && input.Amount.Value <= 0)
        {
            throw new UserFriendlyException("Amount must be greater than zero.");
        }
    }

    private static void ValidateWebhookInput(HandlePaymentWebhookInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Provider))
        {
            throw new UserFriendlyException("Provider cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.EventName))
        {
            throw new UserFriendlyException("EventName cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.Payload))
        {
            throw new UserFriendlyException("Payload cannot be empty.");
        }

        var hasSignature = !string.IsNullOrWhiteSpace(input.Signature);
        var hasTimestamp = !string.IsNullOrWhiteSpace(input.Timestamp);
        if (hasSignature != hasTimestamp)
        {
            throw new UserFriendlyException("Signature and timestamp must be provided together.");
        }
    }

    private static string NormalizeBillingCycle(string billingCycle)
    {
        return string.IsNullOrWhiteSpace(billingCycle) ? "Monthly" : billingCycle.Trim();
    }

    private static string NormalizeCurrency(string currency)
    {
        return string.IsNullOrWhiteSpace(currency) ? "CNY" : currency.Trim().ToUpperInvariant();
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string GenerateOrderNo()
    {
        return $"PO{DateTime.UtcNow:yyyyMMddHHmmssfff}{Random.Shared.Next(1000, 9999)}";
    }

    private PaymentWebhookProviderValidationOptions ResolveProviderValidationOptions(string provider)
    {
        if (_webhookValidationOptions.Providers.TryGetValue(provider, out var options))
        {
            return options;
        }

        return new PaymentWebhookProviderValidationOptions
        {
            RequireSignature = false,
            Secret = string.Empty
        };
    }

    private static void ValidateWebhookSignature(
        HandlePaymentWebhookInput input,
        PaymentWebhookProviderValidationOptions providerValidationOptions)
    {
        if (!providerValidationOptions.RequireSignature)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(providerValidationOptions.Secret))
        {
            throw new UserFriendlyException($"Webhook secret is not configured for provider `{input.Provider}`.");
        }

        var signature = NormalizeOptional(input.Signature);
        var timestamp = NormalizeOptional(input.Timestamp);
        if (signature is null || timestamp is null)
        {
            throw new UserFriendlyException($"Provider `{input.Provider}` requires signature and timestamp.");
        }

        var payload = BuildSignaturePayload(input.Provider, input.EventName, input.ExternalTradeNo, input.Payload, timestamp);
        var expected = ComputeHmacSha256(payload, providerValidationOptions.Secret);
        if (!string.Equals(signature, expected, StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException("Webhook signature validation failed.");
        }
    }

    private static string BuildSignaturePayload(
        string provider,
        string eventName,
        string? externalTradeNo,
        string payload,
        string timestamp)
    {
        return string.Join('|',
            provider.Trim().ToLowerInvariant(),
            eventName.Trim().ToLowerInvariant(),
            NormalizeOptional(externalTradeNo) ?? string.Empty,
            payload.Trim(),
            timestamp.Trim());
    }

    private static string ComputeHmacSha256(string raw, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static PaymentPlanDto MapPlan(PaymentPlan entity)
    {
        return new PaymentPlanDto
        {
            Id = entity.Id,
            Code = entity.Code,
            Name = entity.Name,
            Amount = entity.Amount,
            Currency = entity.Currency,
            BillingCycle = entity.BillingCycle,
            IsEnabled = entity.IsEnabled,
            Description = entity.Description,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static PaymentRequestDto MapRequest(PaymentRequest entity)
    {
        return new PaymentRequestDto
        {
            Id = entity.Id,
            OrderNo = entity.OrderNo,
            TenantId = entity.TenantId,
            UserId = entity.UserId,
            PlanCode = entity.PlanCode,
            Amount = entity.Amount,
            Currency = entity.Currency,
            Provider = entity.Provider,
            Status = entity.Status,
            ExternalTradeNo = entity.ExternalTradeNo,
            FailReason = entity.FailReason,
            PaidTime = entity.PaidTime,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static PaymentWebhookLogDto MapWebhook(PaymentWebhookLog entity)
    {
        return new PaymentWebhookLogDto
        {
            Id = entity.Id,
            Provider = entity.Provider,
            EventName = entity.EventName,
            ExternalTradeNo = entity.ExternalTradeNo,
            Signature = entity.Signature,
            Timestamp = entity.Timestamp,
            IsSignatureValid = entity.IsSignatureValid,
            Payload = entity.Payload,
            IsHandled = entity.IsHandled,
            ResultMessage = entity.ResultMessage,
            CreationTime = entity.CreationTime
        };
    }
}
