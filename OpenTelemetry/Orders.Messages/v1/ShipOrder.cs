namespace Orders.Messages.v1;

public class ShipOrder
{
    public string CustomerName { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
}
