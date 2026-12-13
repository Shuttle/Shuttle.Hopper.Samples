namespace Orders.WebApi.Contracts.v1;

public class RegisterOrder
{
    public decimal Amount { get; set; }
    public string CustomerName { get; set; } = string.Empty;
}
