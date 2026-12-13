using System.Diagnostics;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Orders.Hosting;
using Orders.Messages.v1;
using Orders.WebApi.Contracts.v1;
using Shuttle.Hopper;

namespace Orders.WebApi.Endpoints;

public static class OrderEndpoints
{
    extension(WebApplication app)
    {
        public WebApplication MapOrderEndpoints(ApiVersionSet versionSet)
        {
            var apiVersion1 = new ApiVersion(1, 0);

            app.MapPost("/v{version:apiVersion}/orders", async (RegisterOrder model, IOrderStore orderStore, IBus bus, ILogger<RegisterOrder> logger, CancellationToken cancellationToken) =>
                {
                    if (string.IsNullOrWhiteSpace(model.CustomerName) || model.Amount <= 0)
                    {
                        return Results.BadRequest("A customer name and an amount greater than zero are required.");
                    }

                    var orderId = Guid.NewGuid();
                    var activity = Activity.Current;

                    // Baggage on the current activity is written to the transport message headers by Hopper's
                    // `TraceContextMiddleware`, so it travels with the trace context through every component.
                    activity?.SetTag("orders.order_id", orderId.ToString());
                    activity?.AddBaggage("orders.order_id", orderId.ToString());

                    var order = orderStore.Register(orderId, model.CustomerName, model.Amount, activity?.TraceId.ToHexString() ?? string.Empty);

                    await bus.SendAsync(new ValidateOrder
                    {
                        OrderId = orderId,
                        CustomerName = model.CustomerName,
                        Amount = model.Amount
                    }, cancellationToken: cancellationToken);

                    OrdersTelemetry.OrdersRegistered.Add(1);

                    logger.LogInformation("[order-registered] : order id = '{OrderId}' / customer name = '{CustomerName}' / amount = {Amount}", orderId, model.CustomerName, model.Amount);

                    return Results.Accepted($"/v1/orders/{orderId}", order);
                })
                .Produces<Order>(StatusCodes.Status202Accepted)
                .Produces(StatusCodes.Status400BadRequest)
                .WithApiVersionSet(versionSet)
                .MapToApiVersion(apiVersion1);

            app.MapGet("/v{version:apiVersion}/orders/{id:guid}", (Guid id, IOrderStore orderStore) =>
                {
                    var order = orderStore.Find(id);

                    return order == null ? Results.NotFound() : Results.Ok(order);
                })
                .Produces<Order>()
                .Produces(StatusCodes.Status404NotFound)
                .WithApiVersionSet(versionSet)
                .MapToApiVersion(apiVersion1);

            return app;
        }
    }
}
