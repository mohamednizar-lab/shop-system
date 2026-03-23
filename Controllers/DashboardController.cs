using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSystem.API.Data;
using ShopSystem.API.DTOs;
using ShopSystem.API.Models;

namespace ShopSystem.API.Controllers;

[ApiController]
[Route("dashboard")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardDto>> GetDashboard()
    {
        var totalCategories = await _db.Categories.CountAsync();
        var totalProducts = await _db.Products.CountAsync();
        var lowStockProducts = await _db.Products.CountAsync(p => p.StockQuantity <= 5);
        var totalCustomers = await _db.Customers.CountAsync();
        var totalCustomersDebt = await _db.Customers.SumAsync(c => c.CurrentDebt);
        var totalSuppliersBalance = await _db.Suppliers.SumAsync(s => s.CurrentBalance);

        var cashIn = await _db.CashTransactions.Where(t => t.Type == "in").SumAsync(t => t.Amount);
        var cashOut = await _db.CashTransactions.Where(t => t.Type == "out").SumAsync(t => t.Amount);
        var cashboxBalance = cashIn - cashOut;

        var recentSalesRaw = await _db.Sales
            .Include(s => s.Customer)
            .Include(s => s.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .OrderByDescending(s => s.Date)
            .Take(5)
            .ToListAsync();

        var recentPurchasesRaw = await _db.Purchases
            .Include(p => p.Supplier)
            .Include(p => p.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .OrderByDescending(p => p.Date)
            .Take(5)
            .ToListAsync();

        return Ok(new DashboardDto
        {
            TotalCategories = totalCategories,
            TotalProducts = totalProducts,
            LowStockProducts = lowStockProducts,
            TotalCustomers = totalCustomers,
            TotalCustomersDebt = totalCustomersDebt,
            TotalSuppliersBalance = totalSuppliersBalance,
            CashboxBalance = cashboxBalance,
            RecentSales = recentSalesRaw.Select(MapSale).ToList(),
            RecentPurchases = recentPurchasesRaw.Select(MapPurchase).ToList()
        });
    }

    internal static SaleDto MapSale(Sale s) => new SaleDto
    {
        Id = s.Id,
        InvoiceNumber = s.InvoiceNumber,
        CustomerId = s.CustomerId,
        Customer = s.Customer != null ? CustomersController.MapCustomer(s.Customer) : null,
        Date = s.Date,
        TotalAmount = s.TotalAmount,
        PaidAmount = s.PaidAmount,
        RemainingAmount = s.RemainingAmount,
        PaymentStatus = s.PaymentStatus,
        Notes = s.Notes,
        CreatedAt = s.CreatedAt,
        Items = s.Items.Select(i => new SaleItemDto
        {
            Id = i.Id,
            ProductId = i.ProductId,
            Product = i.Product != null ? ProductsController.MapProduct(i.Product) : null,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            TotalPrice = i.TotalPrice
        }).ToList()
    };

    internal static PurchaseDto MapPurchase(Purchase p) => new PurchaseDto
    {
        Id = p.Id,
        InvoiceNumber = p.InvoiceNumber,
        SupplierId = p.SupplierId,
        Supplier = p.Supplier != null ? SuppliersController.MapSupplier(p.Supplier) : null,
        Date = p.Date,
        TotalAmount = p.TotalAmount,
        PaidAmount = p.PaidAmount,
        RemainingAmount = p.RemainingAmount,
        PaymentStatus = p.PaymentStatus,
        Notes = p.Notes,
        CreatedAt = p.CreatedAt,
        Items = p.Items.Select(i => new PurchaseItemDto
        {
            Id = i.Id,
            ProductId = i.ProductId,
            Product = i.Product != null ? ProductsController.MapProduct(i.Product) : null,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            TotalPrice = i.TotalPrice
        }).ToList()
    };
}
