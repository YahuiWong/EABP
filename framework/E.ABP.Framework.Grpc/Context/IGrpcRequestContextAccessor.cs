namespace E.ABP.Framework.Grpc.Context;

public interface IGrpcRequestContextAccessor
{
    GrpcRequestContext Current { get; set; }
}
