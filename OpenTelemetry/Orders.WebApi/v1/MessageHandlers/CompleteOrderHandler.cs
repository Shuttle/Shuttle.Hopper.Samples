using Orders.Hosting;
using Orders.Messages.v1;
using Shuttle.Contract;
using Shuttle.Hopper;

namespace Orders.WebApi.v1.MessageHandlers;

public class CompleteOrderHandler(ILogger<CompleteOrderHandler> logger, IOrderStore orderStore) : IMessageHandler<CompleteOrder>
{
    public Task HandleAsync(CompleteOrder message, CancellationToken cancellationToken = default)
    {
        Guard.AgainstNull(message);

        var order = orderStore.Complete(message.OrderId, message.TrackingNumber);

        if (order == null)
        {
            logger.LogWarning("[complete-order] : order id = '{OrderId}' was not registered by this web-api instance (it may have been restarted)", message.OrderId);

            return Task.CompletedTask;
        }

        OrdersTelemetry.OrdersCompleted.Add(1);
        OrdersTelemetry.OrderProcessingDuration.Record(order.DurationMilliseconds ?? 0);

        logger.LogInformation("[order-completed] : order id = '{OrderId}' / tracking number = '{TrackingNumber}' / duration = {DurationMilliseconds:F0} ms", order.Id, order.TrackingNumber, order.DurationMilliseconds);

        return Task.CompletedTask;
    }
}
