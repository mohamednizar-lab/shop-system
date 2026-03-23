namespace ShopSystem.API.Models;

public class CashTransaction
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty; // "in" | "out"
    public double Amount { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public string? ReferenceType { get; set; }
    public int? ReferenceId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
