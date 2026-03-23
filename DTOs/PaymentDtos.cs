namespace ShopSystem.API.DTOs;

public class CustomerPaymentDto
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public CustomerDto? Customer { get; set; }
    public double Amount { get; set; }
    public DateTime Date { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CustomerPaymentCreateDto
{
    public int CustomerId { get; set; }
    public double Amount { get; set; }
    public string? Notes { get; set; }
}

public class SupplierPaymentDto
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public SupplierDto? Supplier { get; set; }
    public double Amount { get; set; }
    public DateTime Date { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SupplierPaymentCreateDto
{
    public int SupplierId { get; set; }
    public double Amount { get; set; }
    public string? Notes { get; set; }
}
