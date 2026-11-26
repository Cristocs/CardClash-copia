using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TCGLogicServer.Filters;

// Turns any RpcException from T3 into the right HTTP response,
// so controllers don't need their own try/catch for gRPC errors.
public class GrpcExceptionFilter : IExceptionFilter
{
    private readonly ILogger<GrpcExceptionFilter> _logger;

    public GrpcExceptionFilter(ILogger<GrpcExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not RpcException e)
            return; // not a gRPC error, let ASP.NET handle it

        var (status, message) = e.StatusCode switch
        {
            StatusCode.NotFound => (404, e.Status.Detail),
            StatusCode.InvalidArgument => (400, e.Status.Detail),
            StatusCode.AlreadyExists => (409, e.Status.Detail),
            StatusCode.FailedPrecondition => (409, e.Status.Detail),
            StatusCode.Unavailable => (503, "The data server is not reachable"),
            StatusCode.DeadlineExceeded => (503, "The data server took too long to answer"),
            _ => (500, "Something went wrong in the data server")
        };

        _logger.LogWarning(e, "gRPC call failed with {Code}", e.StatusCode);

        // plain text, like the errors the controllers return themselves, so the client can show it as it is
        context.Result = new ObjectResult(message) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}