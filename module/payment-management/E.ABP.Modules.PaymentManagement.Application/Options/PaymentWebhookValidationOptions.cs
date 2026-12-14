namespace E.ABP.Modules.PaymentManagement.Application.Options;

public class PaymentWebhookValidationOptions
{
    public Dictionary<string, PaymentWebhookProviderValidationOptions> Providers { get; set; } =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Mock"] = new PaymentWebhookProviderValidationOptions
            {
                RequireSignature = false,
                Secret = "mock-secret"
            },
            ["Stripe"] = new PaymentWebhookProviderValidationOptions
            {
                RequireSignature = true,
                Secret = string.Empty
            },
            ["Alipay"] = new PaymentWebhookProviderValidationOptions
            {
                RequireSignature = true,
                Secret = string.Empty
            }
        };
}

public class PaymentWebhookProviderValidationOptions
{
    public bool RequireSignature { get; set; }

    public string Secret { get; set; } = string.Empty;
}
