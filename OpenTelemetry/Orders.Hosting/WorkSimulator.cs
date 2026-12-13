using System.Diagnostics;
using Shuttle.Contract;

namespace Orders.Hosting;

public class WorkSimulator : IWorkSimulator
{
    public async Task SimulateAsync(string operation, CancellationToken cancellationToken = default)
    {
        Guard.AgainstEmpty(operation);

        using var activity = OrdersTelemetry.ActivitySource.StartActivity(operation);

        var start = Stopwatch.GetTimestamp();

        await Task.Delay(TimeSpan.FromMilliseconds(Random.Shared.Next(250, 1250)), cancellationToken).ConfigureAwait(false);

        var duration = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        activity?.SetTag("orders.operation", operation);
        // `orders.order_id` is added as baggage by the web-api and travels with the trace context in the message headers.
        activity?.SetTag("orders.order_id", activity.GetBaggageItem("orders.order_id"));
        activity?.SetTag("orders.work.duration_ms", duration);

        OrdersTelemetry.WorkDuration.Record(duration, new KeyValuePair<string, object?>("orders.operation", operation));
    }
}
