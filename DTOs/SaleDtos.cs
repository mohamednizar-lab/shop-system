namespace ShopSystem.API.DTOs;

public class SaleItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public ProductDto? Product { get; set; }
    public double Quantity { get; set; }
    public double UnitPrice { get; set; }
    public double TotalPrice { get; set; }
}

public class SaleDto
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public CustomerDto? Customer { get; set; }
    public DateTime Date { get; set; }
    public double TotalAmount { get; set; }
    public double PaidAmount { get; set; }
    public double RemainingAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public List<SaleItemDto> Items { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class SaleItemCreateDto
{
    public int ProductId { get; set; }
    public double Quantity { get; set; }
    public double UnitPrice { get; set; }
}

public class SaleCreateDto
{
    public int CustomerId { get; set; }
    public double PaidAmount { get; set; }
    public string? Notes { get; set; }
    public List<SaleItemCreateDto> Items { get; set; } = new();
}
