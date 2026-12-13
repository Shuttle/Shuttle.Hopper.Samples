namespace Orders.WebApi.Contracts.v1;

public class Order
{
    public decimal Amount { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public double? DurationMilliseconds { get; set; }
    public Guid Id { get; set; }
    public DateTimeOffset RegisteredAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string TraceId { get; set; } = string.Empty;
    public string TrackingNumber { get; set; } = string.Empty;
}
