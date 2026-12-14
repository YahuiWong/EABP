using System.Threading;

namespace E.ABP.Framework.Grpc.Context;

public sealed class AsyncLocalGrpcRequestContextAccessor : IGrpcRequestContextAccessor
{
    private static readonly AsyncLocal<GrpcRequestContextHolder> Local = new();

    public GrpcRequestContext Current
    {
        get => Local.Value?.Context ?? new GrpcRequestContext();
        set
        {
            var holder = Local.Value;
            if (holder is not null)
            {
                holder.Context = null;
            }

            if (value is not null)
            {
                Local.Value = new GrpcRequestContextHolder { Context = value };
            }
        }
    }

    private sealed class GrpcRequestContextHolder
    {
        public GrpcRequestContext? Context;
    }
}
