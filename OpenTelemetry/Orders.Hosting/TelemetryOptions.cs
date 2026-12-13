namespace Orders.Hosting;

public class TelemetryOptions
{
    public const string SectionName = "Orders:Telemetry";

    /// <summary>
    ///     Root spans with any of these names are dropped by the `IgnoreRootSpanSampler`.  Hopper wraps every poll of an
    ///     inbox in an `InboxMessageMiddleware` span, which is a root span of its own and would otherwise flood Tempo with
    ///     single-span traces; the span for each message handled is parented to the trace context carried in the message
    ///     headers, so it remains part of the distributed trace.
    /// </summary>
    public List<string> IgnoredRootSpanNames { get; set; } = [];

    public int MetricExportIntervalMilliseconds { get; set; } = 10000;
    public string OtlpEndpoint { get; set; } = "http://localhost:4317";
    public string ServiceName { get; set; } = string.Empty;
}
