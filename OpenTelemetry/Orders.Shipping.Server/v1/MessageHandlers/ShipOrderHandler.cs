using Microsoft.Extensions.Logging;
using Orders.Hosting;
using Orders.Messages.v1;
using Shuttle.Contract;
using Shuttle.Hopper;

namespace Orders.Shipping.Server.v1.MessageHandlers;

public class ShipOrderHandler(ILogger<ShipOrderHandler> logger, IWorkSimulator workSimulator) : IContextMessageHandler<ShipOrder>
{
    public async Task HandleAsync(IHandlerContext<ShipOrder> context, CancellationToken cancellationToken = default)
    {
        var message = Guard.AgainstNull(context).Message;

        logger.LogInformation("[ship-order] : order id = '{OrderId}' / customer name = '{CustomerName}'", message.OrderId, message.CustomerName);

        await workSimulator.SimulateAsync("ship-order", cancellationToken);

        var trackingNumber = $"TRK-{Random.Shared.Next(100000, 999999)}";

        await context.SendAsync(new CompleteOrder
        {
            OrderId = message.OrderId,
            TrackingNumber = trackingNumber
        }, cancellationToken: cancellationToken);

        logger.LogInformation("[order-shipped] : order id = '{OrderId}' / tracking number = '{TrackingNumber}'", message.OrderId, trackingNumber);
    }
}
