using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSystem.API.Data;
using ShopSystem.API.DTOs;
using ShopSystem.API.Models;

namespace ShopSystem.API.Controllers;

[ApiController]
[Route("sales")]
public class SalesController : ControllerBase
{
    private readonly AppDbContext _db;

    public SalesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<SaleDto>>> GetAll()
    {
        var sales = await _db.Sales
            .Include(s => s.Customer)
            .Include(s => s.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .OrderByDescending(s => s.Date)
            .ToListAsync();

        return Ok(sales.Select(DashboardController.MapSale).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<SaleDto>> Create([FromBody] SaleCreateDto dto)
    {
        // 1. Validate customer
        var customer = await _db.Customers.FindAsync(dto.CustomerId);
        if (customer == null)
            return BadRequest(new { detail = "العميل غير موجود" });

        // 2. Validate items
        if (dto.Items == null || !dto.Items.Any())
            return BadRequest(new { detail = "يجب إضافة منتج واحد على الأقل" });

        // 3. Check stock (aggregate per product)
        var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();

        var aggregated = dto.Items
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

        foreach (var (productId, quantity) in aggregated)
        {
            var product = products.FirstOrDefault(p => p.Id == productId);
            if (product == null)
                return BadRequest(new { detail = $"المنتج {productId} غير موجود" });
            if (product.StockQuantity < quantity)
                return BadRequest(new { detail = $"الكمية المطلوبة من {product.Name} أكبر من المخزون المتاح ({product.StockQuantity})" });
        }

        // 4. Calculate total
        var totalAmount = dto.Items.Sum(i => i.Quantity * i.UnitPrice);

        // 5. Validate paid
        if (dto.PaidAmount > totalAmount)
            return BadRequest(new { detail = "المبلغ المدفوع أكبر من إجمالي الفاتورة" });

        var remainingAmount = totalAmount - dto.PaidAmount;

        // 6. Generate invoice number
        var invoiceNumber = await GenerateInvoiceNumber("SAL");

        // 7. Create sale
        var sale = new Sale
        {
            InvoiceNumber = invoiceNumber,
            CustomerId = dto.CustomerId,
            Date = DateTime.UtcNow,
            TotalAmount = totalAmount,
            PaidAmount = dto.PaidAmount,
            RemainingAmount = remainingAmount,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };
        _db.Sales.Add(sale);
        await _db.SaveChangesAsync();

        // 7. Create items + deduct stock
        foreach (var itemDto in dto.Items)
        {
            var product = products.First(p => p.Id == itemDto.ProductId);
            var item = new SaleItem
            {
                SaleId = sale.Id,
                ProductId = itemDto.ProductId,
                Quantity = itemDto.Quantity,
                UnitPrice = itemDto.UnitPrice,
                TotalPrice = itemDto.Quantity * itemDto.UnitPrice
            };
            _db.SaleItems.Add(item);
            product.StockQuantity -= itemDto.Quantity;
        }

        // 8. Update customer debt
        if (remainingAmount > 0)
            customer.CurrentDebt += remainingAmount;

        // 9. Create cash transaction
        if (dto.PaidAmount > 0)
        {
            _db.CashTransactions.Add(new CashTransaction
            {
                Type = "in",
                Amount = dto.PaidAmount,
                Date = DateTime.UtcNow,
                ReferenceType = "sale",
                ReferenceId = sale.Id,
                Notes = $"فاتورة بيع {invoiceNumber}",
                CreatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();

        // 10. Return full DTO
        var full = await _db.Sales
            .Include(s => s.Customer)
            .Include(s => s.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .FirstAsync(s => s.Id == sale.Id);

        return CreatedAtAction(nameof(GetById), new { id = sale.Id }, DashboardController.MapSale(full));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SaleDto>> GetById(int id)
    {
        var sale = await _db.Sales
            .Include(s => s.Customer)
            .Include(s => s.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (sale == null)
            return NotFound(new { detail = "الفاتورة غير موجودة" });

        return Ok(DashboardController.MapSale(sale));
    }

    private async Task<string> GenerateInvoiceNumber(string prefix)
    {
        var date = DateTime.UtcNow.ToString("yyyyMMdd");
        var count = await _db.Sales.CountAsync(s => s.InvoiceNumber.StartsWith($"{prefix}-{date}"));
        return $"{prefix}-{date}-{(count + 1):0000}";
    }
}
