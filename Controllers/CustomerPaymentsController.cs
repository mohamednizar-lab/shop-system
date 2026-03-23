using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSystem.API.Data;
using ShopSystem.API.DTOs;
using ShopSystem.API.Models;

namespace ShopSystem.API.Controllers;

[ApiController]
[Route("customer-payments")]
public class CustomerPaymentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomerPaymentsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<CustomerPaymentDto>>> GetAll()
    {
        var payments = await _db.CustomerPayments
            .Include(p => p.Customer)
            .OrderByDescending(p => p.Date)
            .ToListAsync();

        return Ok(payments.Select(MapPayment).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<CustomerPaymentDto>> Create([FromBody] CustomerPaymentCreateDto dto)
    {
        // 1. Validate customer
        var customer = await _db.Customers.FindAsync(dto.CustomerId);
        if (customer == null)
            return BadRequest(new { detail = "العميل غير موجود" });

        // 2. Validate debt
        if (customer.CurrentDebt <= 0)
            return BadRequest(new { detail = "العميل ليس لديه رصيد مستحق" });

        // 3. Validate amount
        if (dto.Amount > customer.CurrentDebt)
            return BadRequest(new { detail = $"المبلغ المدفوع أكبر من الدين المستحق ({customer.CurrentDebt})" });

        // 4. Create payment
        var payment = new CustomerPayment
        {
            CustomerId = dto.CustomerId,
            Amount = dto.Amount,
            Date = DateTime.UtcNow,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };
        _db.CustomerPayments.Add(payment);
        await _db.SaveChangesAsync();

        // 5. Reduce debt
        customer.CurrentDebt -= dto.Amount;

        // 6. Create cash transaction
        _db.CashTransactions.Add(new CashTransaction
        {
            Type = "in",
            Amount = dto.Amount,
            Date = DateTime.UtcNow,
            ReferenceType = "customer_payment",
            ReferenceId = payment.Id,
            Notes = $"تحصيل دين من العميل {customer.Name}",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        var full = await _db.CustomerPayments.Include(p => p.Customer).FirstAsync(p => p.Id == payment.Id);
        return CreatedAtAction(nameof(GetById), new { id = payment.Id }, MapPayment(full));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CustomerPaymentDto>> GetById(int id)
    {
        var payment = await _db.CustomerPayments.Include(p => p.Customer).FirstOrDefaultAsync(p => p.Id == id);
        if (payment == null)
            return NotFound(new { detail = "الدفعة غير موجودة" });
        return Ok(MapPayment(payment));
    }

    private static CustomerPaymentDto MapPayment(CustomerPayment p) => new CustomerPaymentDto
    {
        Id = p.Id,
        CustomerId = p.CustomerId,
        Customer = p.Customer != null ? CustomersController.MapCustomer(p.Customer) : null,
        Amount = p.Amount,
        Date = p.Date,
        Notes = p.Notes,
        CreatedAt = p.CreatedAt
    };
}
