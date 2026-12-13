namespace Orders.Messages.v1;

public class ProcessPayment
{
    public decimal Amount { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
}
