using System.Collections.Concurrent;
using Orders.WebApi.Contracts.v1;
using Shuttle.Contract;

namespace Orders.WebApi;

public class OrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public Order? Complete(Guid id, string trackingNumber)
    {
        if (!_orders.TryGetValue(id, out var order))
        {
            return null;
        }

        lock (order)
        {
            if (order.CompletedAt.HasValue)
            {
                return order;
            }

            order.CompletedAt = DateTimeOffset.UtcNow;
            order.DurationMilliseconds = (order.CompletedAt.Value - order.RegisteredAt).TotalMilliseconds;
            order.Status = "Completed";
            order.TrackingNumber = trackingNumber;
        }

        return order;
    }

    public Order? Find(Guid id)
    {
        return _orders.TryGetValue(id, out var order) ? order : null;
    }

    public Order Register(Guid id, string customerName, decimal amount, string traceId)
    {
        var order = new Order
        {
            Id = id,
            CustomerName = Guard.AgainstEmpty(customerName),
            Amount = amount,
            TraceId = traceId,
            RegisteredAt = DateTimeOffset.UtcNow,
            Status = "Processing"
        };

        _orders[id] = order;

        return order;
    }
}
