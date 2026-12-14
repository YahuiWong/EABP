using E.ABP.Framework.Grpc.Context;
using Shouldly;

namespace E.ABP.Framework.Grpc.Test;

public class AsyncLocalGrpcRequestContextAccessorTests
{
    [Fact]
    public void Current_Should_Return_Assigned_Context()
    {
        var accessor = new AsyncLocalGrpcRequestContextAccessor();
        var expected = new GrpcRequestContext
        {
            TenantId = Guid.NewGuid().ToString("D"),
            UserId = Guid.NewGuid().ToString("D"),
            CorrelationId = Guid.NewGuid().ToString("D")
        };

        accessor.Current = expected;

        accessor.Current.TenantId.ShouldBe(expected.TenantId);
        accessor.Current.UserId.ShouldBe(expected.UserId);
        accessor.Current.CorrelationId.ShouldBe(expected.CorrelationId);
    }
}
