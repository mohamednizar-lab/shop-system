namespace ShopSystem.API.Models;

public class CustomerPayment
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public double Amount { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Customer Customer { get; set; } = null!;
}
