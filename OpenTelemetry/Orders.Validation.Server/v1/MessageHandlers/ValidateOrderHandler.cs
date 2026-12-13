using Microsoft.Extensions.Logging;
using Orders.Hosting;
using Orders.Messages.v1;
using Shuttle.Contract;
using Shuttle.Hopper;

namespace Orders.Validation.Server.v1.MessageHandlers;

public class ValidateOrderHandler(ILogger<ValidateOrderHandler> logger, IWorkSimulator workSimulator) : IContextMessageHandler<ValidateOrder>
{
    public async Task HandleAsync(IHandlerContext<ValidateOrder> context, CancellationToken cancellationToken = default)
    {
        var message = Guard.AgainstNull(context).Message;

        logger.LogInformation("[validate-order] : order id = '{OrderId}' / customer name = '{CustomerName}' / amount = {Amount}", message.OrderId, message.CustomerName, message.Amount);

        await workSimulator.SimulateAsync("validate-order", cancellationToken);

        await context.SendAsync(new ProcessPayment
        {
            OrderId = message.OrderId,
            CustomerName = message.CustomerName,
            Amount = message.Amount
        }, cancellationToken: cancellationToken);

        logger.LogInformation("[order-validated] : order id = '{OrderId}'", message.OrderId);
    }
}
