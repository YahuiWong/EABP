namespace E.ABP.Framework.Gateway.Options;

public class EabpGatewayOptions
{
    public string TenantHeaderName { get; set; } = "__tenant";

    public string CorrelationHeaderName { get; set; } = "X-Correlation-Id";

    public bool CopyAuthorizationHeader { get; set; } = true;
}
