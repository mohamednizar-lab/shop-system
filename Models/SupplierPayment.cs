namespace ShopSystem.API.Models;

public class SupplierPayment
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public double Amount { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Supplier Supplier { get; set; } = null!;
}
