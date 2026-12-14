using System.Security.Cryptography;
using System.Text;
using E.ABP.Modules.PaymentManagement.Application.Contracts.Dtos;
using E.ABP.Modules.PaymentManagement.Application.Options;
using E.ABP.Modules.PaymentManagement.Application.Services;
using E.ABP.Modules.PaymentManagement.Domain.Shared.Enums;
using Microsoft.Extensions.Options;
using Shouldly;
using Volo.Abp;

namespace E.ABP.Modules.PaymentManagement.Application.Test;

public class PaymentManagementServiceTests
{
    [Fact]
    public async Task Request_Should_Be_Created_And_Paid()
    {
        var service = CreateService();

        await service.UpsertPlanAsync(new UpsertPaymentPlanInput
        {
            Code = "pro-monthly",
            Name = "Pro Monthly",
            Amount = 99,
            Currency = "CNY"
        });

        var created = await service.CreateRequestAsync(new CreatePaymentRequestInput
        {
            PlanCode = "pro-monthly",
            Provider = "MockPay"
        });

        created.Status.ShouldBe(PaymentRequestStatus.Pending);

        var paid = await service.MarkAsPaidAsync(new ChangePaymentRequestStatusInput
        {
            PaymentRequestId = created.Id,
            ExternalTradeNo = "trade-001"
        });

        paid.Status.ShouldBe(PaymentRequestStatus.Paid);
        paid.ExternalTradeNo.ShouldBe("trade-001");
    }

    [Fact]
    public async Task Webhook_Should_Be_Idempotent()
    {
        var service = CreateService();

        await service.UpsertPlanAsync(new UpsertPaymentPlanInput
        {
            Code = "starter",
            Name = "Starter",
            Amount = 10
        });

        var request = await service.CreateRequestAsync(new CreatePaymentRequestInput
        {
            PlanCode = "starter"
        });

        var first = await service.HandleWebhookAsync(new HandlePaymentWebhookInput
        {
            Provider = "MockPay",
            EventName = "payment.succeeded",
            ExternalTradeNo = "mock-123",
            OrderNo = request.OrderNo,
            Payload = "{\"ok\":true}",
            IsSuccess = true
        });

        var second = await service.HandleWebhookAsync(new HandlePaymentWebhookInput
        {
            Provider = "MockPay",
            EventName = "payment.succeeded",
            ExternalTradeNo = "mock-123",
            OrderNo = request.OrderNo,
            Payload = "{\"ok\":true}",
            IsSuccess = true
        });

        first.Id.ShouldBe(second.Id);
        (await service.GetWebhookLogsAsync("MockPay")).Count.ShouldBe(1);
    }

    [Fact]
    public async Task Webhook_Should_Validate_Signature_When_Provider_Requires()
    {
        const string provider = "Stripe";
        const string timestamp = "1773029999";
        const string payload = "{\"ok\":true}";
        const string externalTradeNo = "trade-1";
        const string secret = "stripe-unit-secret";
        var service = CreateService(new PaymentWebhookValidationOptions
        {
            Providers = new Dictionary<string, PaymentWebhookProviderValidationOptions>(StringComparer.OrdinalIgnoreCase)
            {
                [provider] = new() { RequireSignature = true, Secret = secret }
            }
        });

        var goodSignature = ComputeSignature(provider, "payment.succeeded", externalTradeNo, payload, timestamp, secret);
        var result = await service.HandleWebhookAsync(new HandlePaymentWebhookInput
        {
            Provider = provider,
            EventName = "payment.succeeded",
            ExternalTradeNo = externalTradeNo,
            Payload = payload,
            IsSuccess = true,
            Signature = goodSignature,
            Timestamp = timestamp
        });

        result.IsSignatureValid.ShouldBeTrue();
        result.Signature.ShouldBe(goodSignature);
    }

    [Fact]
    public async Task Webhook_Should_Reject_Invalid_Signature()
    {
        var service = CreateService(new PaymentWebhookValidationOptions
        {
            Providers = new Dictionary<string, PaymentWebhookProviderValidationOptions>(StringComparer.OrdinalIgnoreCase)
            {
                ["Stripe"] = new() { RequireSignature = true, Secret = "stripe-unit-secret" }
            }
        });

        await Should.ThrowAsync<UserFriendlyException>(() => service.HandleWebhookAsync(new HandlePaymentWebhookInput
        {
            Provider = "Stripe",
            EventName = "payment.failed",
            ExternalTradeNo = "trade-2",
            Payload = "{\"ok\":false}",
            IsSuccess = false,
            Signature = "bad-signature",
            Timestamp = "1773030000"
        }));
    }

    private static PaymentManagementService CreateService()
    {
        return CreateService(new PaymentWebhookValidationOptions());
    }

    private static PaymentManagementService CreateService(PaymentWebhookValidationOptions options)
    {
        return new PaymentManagementService(
            new InMemoryPaymentPlanStore(),
            new InMemoryPaymentRequestStore(),
            new InMemoryPaymentWebhookLogStore(),
            Microsoft.Extensions.Options.Options.Create(options));
    }

    private static string ComputeSignature(
        string provider,
        string eventName,
        string externalTradeNo,
        string payload,
        string timestamp,
        string secret)
    {
        var signPayload = string.Join('|',
            provider.Trim().ToLowerInvariant(),
            eventName.Trim().ToLowerInvariant(),
            externalTradeNo.Trim(),
            payload.Trim(),
            timestamp.Trim());
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(signPayload))).ToLowerInvariant();
    }
}
