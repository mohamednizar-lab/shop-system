namespace ShopSystem.API.DTOs;

public class PurchaseItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public ProductDto? Product { get; set; }
    public double Quantity { get; set; }
    public double UnitPrice { get; set; }
    public double TotalPrice { get; set; }
}

public class PurchaseDto
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public SupplierDto? Supplier { get; set; }
    public DateTime Date { get; set; }
    public double TotalAmount { get; set; }
    public double PaidAmount { get; set; }
    public double RemainingAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public List<PurchaseItemDto> Items { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class PurchaseItemCreateDto
{
    public int ProductId { get; set; }
    public double Quantity { get; set; }
    public double UnitPrice { get; set; }
}

public class PurchaseCreateDto
{
    public int SupplierId { get; set; }
    public double PaidAmount { get; set; }
    public string? Notes { get; set; }
    public List<PurchaseItemCreateDto> Items { get; set; } = new();
}
