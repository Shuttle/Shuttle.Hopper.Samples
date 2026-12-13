using Microsoft.Extensions.Logging;
using Orders.Hosting;
using Orders.Messages.v1;
using Shuttle.Contract;
using Shuttle.Hopper;

namespace Orders.Payment.Server.v1.MessageHandlers;

public class ProcessPaymentHandler(ILogger<ProcessPaymentHandler> logger, IWorkSimulator workSimulator) : IContextMessageHandler<ProcessPayment>
{
    public async Task HandleAsync(IHandlerContext<ProcessPayment> context, CancellationToken cancellationToken = default)
    {
        var message = Guard.AgainstNull(context).Message;

        logger.LogInformation("[process-payment] : order id = '{OrderId}' / amount = {Amount}", message.OrderId, message.Amount);

        await workSimulator.SimulateAsync("process-payment", cancellationToken);

        await context.SendAsync(new ShipOrder
        {
            OrderId = message.OrderId,
            CustomerName = message.CustomerName
        }, cancellationToken: cancellationToken);

        logger.LogInformation("[payment-processed] : order id = '{OrderId}'", message.OrderId);
    }
}
