namespace E.ABP.Framework.Grpc.Options;

public class GrpcCommunicationOptions
{
    public string TenantIdHeaderName { get; set; } = "x-eabp-tenant-id";

    public string UserIdHeaderName { get; set; } = "x-eabp-user-id";

    public string CorrelationIdHeaderName { get; set; } = "x-eabp-correlation-id";
}
