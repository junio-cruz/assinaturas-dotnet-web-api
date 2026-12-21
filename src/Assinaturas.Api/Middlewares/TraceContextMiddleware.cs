using Assinaturas.Application.Common.Telemetry;

namespace Assinaturas.Api.Middlewares;

public sealed class TraceContextMiddleware
{
    private readonly RequestDelegate _next;

    public TraceContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var traceId = ExtrairTraceId(context.Request);

        TraceContext.Current = traceId;
        context.Items["trace_id"] = traceId;
        context.Response.Headers["x-trace-id"] = traceId;

        await _next(context);
    }

    private static string ExtrairTraceId(HttpRequest request)
    {
        var traceparent = request.Headers["traceparent"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(traceparent))
        {
            // W3C Trace Context: "00-{trace-id}-{span-id}-{flags}"
            var partes = traceparent.Split('-');
            if (partes.Length >= 4 && partes[1].Length == 32)
                return $"{partes[1][..8]}-{partes[1][8..12]}-{partes[1][12..16]}-{partes[1][16..20]}-{partes[1][20..]}";
        }

        var xTraceId = request.Headers["x-trace-id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(xTraceId))
            return xTraceId;

        return Guid.NewGuid().ToString();
    }
}
