namespace ShopSystem.API.DTOs;

public class ProductDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public CategoryDto? Category { get; set; }
    public double BuyPrice { get; set; }
    public double SellPrice { get; set; }
    public double StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ProductCreateDto
{
    public string? Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public double BuyPrice { get; set; } = 0;
    public double SellPrice { get; set; } = 0;
    public double StockQuantity { get; set; } = 0;
    public string? ImageUrl { get; set; }
    public string? Notes { get; set; }
}

public class ProductUpdateDto
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public int? CategoryId { get; set; }
    public double? BuyPrice { get; set; }
    public double? SellPrice { get; set; }
    public double? StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public string? Notes { get; set; }
}
