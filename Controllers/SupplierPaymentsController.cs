using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSystem.API.Data;
using ShopSystem.API.DTOs;
using ShopSystem.API.Models;

namespace ShopSystem.API.Controllers;

[ApiController]
[Route("supplier-payments")]
public class SupplierPaymentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public SupplierPaymentsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<SupplierPaymentDto>>> GetAll()
    {
        var payments = await _db.SupplierPayments
            .Include(p => p.Supplier)
            .OrderByDescending(p => p.Date)
            .ToListAsync();

        return Ok(payments.Select(MapPayment).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<SupplierPaymentDto>> Create([FromBody] SupplierPaymentCreateDto dto)
    {
        // 1. Validate supplier
        var supplier = await _db.Suppliers.FindAsync(dto.SupplierId);
        if (supplier == null)
            return BadRequest(new { detail = "المورد غير موجود" });

        // 2. Validate balance
        if (supplier.CurrentBalance <= 0)
            return BadRequest(new { detail = "المورد ليس لديه رصيد مستحق" });

        // 3. Validate amount
        if (dto.Amount > supplier.CurrentBalance)
            return BadRequest(new { detail = $"المبلغ المدفوع أكبر من الرصيد المستحق ({supplier.CurrentBalance})" });

        // 4. Create payment
        var payment = new SupplierPayment
        {
            SupplierId = dto.SupplierId,
            Amount = dto.Amount,
            Date = DateTime.UtcNow,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };
        _db.SupplierPayments.Add(payment);
        await _db.SaveChangesAsync();

        // 5. Reduce balance
        supplier.CurrentBalance -= dto.Amount;

        // 6. Create cash transaction
        _db.CashTransactions.Add(new CashTransaction
        {
            Type = "out",
            Amount = dto.Amount,
            Date = DateTime.UtcNow,
            ReferenceType = "supplier_payment",
            ReferenceId = payment.Id,
            Notes = $"سداد مستحقات للمورد {supplier.Name}",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        var full = await _db.SupplierPayments.Include(p => p.Supplier).FirstAsync(p => p.Id == payment.Id);
        return CreatedAtAction(nameof(GetById), new { id = payment.Id }, MapPayment(full));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SupplierPaymentDto>> GetById(int id)
    {
        var payment = await _db.SupplierPayments.Include(p => p.Supplier).FirstOrDefaultAsync(p => p.Id == id);
        if (payment == null)
            return NotFound(new { detail = "الدفعة غير موجودة" });
        return Ok(MapPayment(payment));
    }

    private static SupplierPaymentDto MapPayment(SupplierPayment p) => new SupplierPaymentDto
    {
        Id = p.Id,
        SupplierId = p.SupplierId,
        Supplier = p.Supplier != null ? SuppliersController.MapSupplier(p.Supplier) : null,
        Amount = p.Amount,
        Date = p.Date,
        Notes = p.Notes,
        CreatedAt = p.CreatedAt
    };
}
