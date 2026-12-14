namespace E.ABP.Framework.Grpc.Context;

public sealed class GrpcRequestContext
{
    public string? TenantId { get; init; }

    public string? UserId { get; init; }

    public string? CorrelationId { get; init; }
}
