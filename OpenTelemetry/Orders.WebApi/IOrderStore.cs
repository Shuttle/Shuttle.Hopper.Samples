using Orders.WebApi.Contracts.v1;

namespace Orders.WebApi;

/// <summary>
///     An in-memory record of the orders registered by this web-api instance; just enough state for the front-end to
///     poll for the completion of the distributed processing.
/// </summary>
public interface IOrderStore
{
    Order? Complete(Guid id, string trackingNumber);
    Order? Find(Guid id);
    Order Register(Guid id, string customerName, decimal amount, string traceId);
}
