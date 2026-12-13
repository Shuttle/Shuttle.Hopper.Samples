namespace Orders.Hosting;

public interface IWorkSimulator
{
    /// <summary>
    ///     Simulates the work of a processing component by waiting for a random duration within an `Orders` span named
    ///     after the operation, and records the duration against the `orders.work.duration` histogram.
    /// </summary>
    Task SimulateAsync(string operation, CancellationToken cancellationToken = default);
}
