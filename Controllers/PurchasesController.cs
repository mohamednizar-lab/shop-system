using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSystem.API.Data;
using ShopSystem.API.DTOs;
using ShopSystem.API.Models;

namespace ShopSystem.API.Controllers;

[ApiController]
[Route("purchases")]
public class PurchasesController : ControllerBase
{
    private readonly AppDbContext _db;

    public PurchasesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<PurchaseDto>>> GetAll()
    {
        var purchases = await _db.Purchases
            .Include(p => p.Supplier)
            .Include(p => p.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .OrderByDescending(p => p.Date)
            .ToListAsync();

        return Ok(purchases.Select(DashboardController.MapPurchase).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<PurchaseDto>> Create([FromBody] PurchaseCreateDto dto)
    {
        // 1. Validate supplier
        var supplier = await _db.Suppliers.FindAsync(dto.SupplierId);
        if (supplier == null)
            return BadRequest(new { detail = "المورد غير موجود" });

        // 2. Validate items
        if (dto.Items == null || !dto.Items.Any())
            return BadRequest(new { detail = "يجب إضافة منتج واحد على الأقل" });

        // 3. Load products and update stock + buy price
        var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();

        foreach (var itemDto in dto.Items)
        {
            var product = products.FirstOrDefault(p => p.Id == itemDto.ProductId);
            if (product == null)
                return BadRequest(new { detail = $"المنتج {itemDto.ProductId} غير موجود" });
            product.StockQuantity += itemDto.Quantity;
            product.BuyPrice = itemDto.UnitPrice;
        }

        // 4. Calculate total
        var totalAmount = dto.Items.Sum(i => i.Quantity * i.UnitPrice);

        // 5. Validate paid
        if (dto.PaidAmount > totalAmount)
            return BadRequest(new { detail = "المبلغ المدفوع أكبر من إجمالي الفاتورة" });

        var remainingAmount = totalAmount - dto.PaidAmount;

        // 6. Generate invoice number
        var invoiceNumber = await GenerateInvoiceNumber("PUR");

        // 7. Create purchase
        var purchase = new Purchase
        {
            InvoiceNumber = invoiceNumber,
            SupplierId = dto.SupplierId,
            Date = DateTime.UtcNow,
            TotalAmount = totalAmount,
            PaidAmount = dto.PaidAmount,
            RemainingAmount = remainingAmount,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };
        _db.Purchases.Add(purchase);
        await _db.SaveChangesAsync();

        // Create items
        foreach (var itemDto in dto.Items)
        {
            _db.PurchaseItems.Add(new PurchaseItem
            {
                PurchaseId = purchase.Id,
                ProductId = itemDto.ProductId,
                Quantity = itemDto.Quantity,
                UnitPrice = itemDto.UnitPrice,
                TotalPrice = itemDto.Quantity * itemDto.UnitPrice
            });
        }

        // 8. Update supplier balance
        if (remainingAmount > 0)
            supplier.CurrentBalance += remainingAmount;

        // 9. Create cash transaction
        if (dto.PaidAmount > 0)
        {
            _db.CashTransactions.Add(new CashTransaction
            {
                Type = "out",
                Amount = dto.PaidAmount,
                Date = DateTime.UtcNow,
                ReferenceType = "purchase",
                ReferenceId = purchase.Id,
                Notes = $"فاتورة شراء {invoiceNumber}",
                CreatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();

        // 10. Return full DTO
        var full = await _db.Purchases
            .Include(p => p.Supplier)
            .Include(p => p.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .FirstAsync(p => p.Id == purchase.Id);

        return CreatedAtAction(nameof(GetById), new { id = purchase.Id }, DashboardController.MapPurchase(full));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PurchaseDto>> GetById(int id)
    {
        var purchase = await _db.Purchases
            .Include(p => p.Supplier)
            .Include(p => p.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (purchase == null)
            return NotFound(new { detail = "الفاتورة غير موجودة" });

        return Ok(DashboardController.MapPurchase(purchase));
    }

    private async Task<string> GenerateInvoiceNumber(string prefix)
    {
        var date = DateTime.UtcNow.ToString("yyyyMMdd");
        var count = await _db.Purchases.CountAsync(p => p.InvoiceNumber.StartsWith($"{prefix}-{date}"));
        return $"{prefix}-{date}-{(count + 1):0000}";
    }
}
