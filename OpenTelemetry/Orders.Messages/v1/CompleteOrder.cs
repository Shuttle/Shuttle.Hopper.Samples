namespace Orders.Messages.v1;

public class CompleteOrder
{
    public Guid OrderId { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
}
