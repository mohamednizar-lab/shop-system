namespace ShopSystem.API.DTOs;

public class DashboardDto
{
    public int TotalCategories { get; set; }
    public int TotalProducts { get; set; }
    public int LowStockProducts { get; set; }
    public int TotalCustomers { get; set; }
    public double TotalCustomersDebt { get; set; }
    public double TotalSuppliersBalance { get; set; }
    public double CashboxBalance { get; set; }
    public List<SaleDto> RecentSales { get; set; } = new();
    public List<PurchaseDto> RecentPurchases { get; set; } = new();
}
