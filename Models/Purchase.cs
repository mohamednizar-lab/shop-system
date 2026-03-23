namespace ShopSystem.API.Models;

public class Purchase
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public double TotalAmount { get; set; } = 0;
    public double PaidAmount { get; set; } = 0;
    public double RemainingAmount { get; set; } = 0;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Supplier Supplier { get; set; } = null!;
    public ICollection<PurchaseItem> Items { get; set; } = new List<PurchaseItem>();

    public string PaymentStatus =>
        RemainingAmount <= 0 ? "paid" :
        PaidAmount <= 0 ? "unpaid" :
        "partial";
}
