namespace Assinaturas.Application.Common.Telemetry;

public static class TraceContext
{
    private static readonly AsyncLocal<string?> CurrentTraceId = new();

    public static string? Current
    {
        get => CurrentTraceId.Value;
        set => CurrentTraceId.Value = value;
    }
}
