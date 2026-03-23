using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSystem.API.Data;
using ShopSystem.API.DTOs;
using ShopSystem.API.Models;

namespace ShopSystem.API.Controllers;

[ApiController]
[Route("customers")]
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<CustomerDto>>> GetAll([FromQuery] string? search)
    {
        var query = _db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(c =>
                c.Name.ToLower().Contains(s) ||
                c.Code.ToLower().Contains(s) ||
                (c.Phone != null && c.Phone.ToLower().Contains(s)));
        }
        var customers = await query.OrderBy(c => c.Name).ToListAsync();
        return Ok(customers.Select(MapCustomer).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CustomerCreateDto dto)
    {
        var code = dto.Code;
        if (string.IsNullOrWhiteSpace(code))
            code = await GenerateUniqueCode("CUS-", 6);

        var customer = new Customer
        {
            Code = code,
            Name = dto.Name,
            Phone = dto.Phone,
            Address = dto.Address,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, MapCustomer(customer));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CustomerDto>> GetById(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null)
            return NotFound(new { detail = "العميل غير موجود" });
        return Ok(MapCustomer(customer));
    }

    [HttpGet("{id}/profile")]
    public async Task<ActionResult<CustomerProfileDto>> GetProfile(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null)
            return NotFound(new { detail = "العميل غير موجود" });

        var sales = await _db.Sales
            .Include(s => s.Customer)
            .Include(s => s.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Category)
            .Where(s => s.CustomerId == id)
            .OrderByDescending(s => s.Date)
            .ToListAsync();

        var payments = await _db.CustomerPayments
            .Include(p => p.Customer)
            .Where(p => p.CustomerId == id)
            .OrderByDescending(p => p.Date)
            .ToListAsync();

        var totalInvoiced = sales.Sum(s => s.TotalAmount);
        var totalPaidAtInvoice = sales.Sum(s => s.PaidAmount);
        var totalPayments = payments.Sum(p => p.Amount);
        var totalOutstanding = customer.CurrentDebt;

        var profile = new CustomerProfileDto
        {
            Customer = MapCustomer(customer),
            Sales = sales.Select(DashboardController.MapSale).ToList(),
            Payments = payments.Select(p => new CustomerPaymentDto
            {
                Id = p.Id,
                CustomerId = p.CustomerId,
                Customer = MapCustomer(p.Customer),
                Amount = p.Amount,
                Date = p.Date,
                Notes = p.Notes,
                CreatedAt = p.CreatedAt
            }).ToList(),
            DebtSummary = new CustomerDebtSummaryDto
            {
                InvoiceCount = sales.Count,
                TotalInvoiced = totalInvoiced,
                TotalPaidAtInvoice = totalPaidAtInvoice,
                TotalPayments = totalPayments,
                TotalOutstanding = totalOutstanding
            }
        };

        return Ok(profile);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<CustomerDto>> Update(int id, [FromBody] CustomerUpdateDto dto)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null)
            return NotFound(new { detail = "العميل غير موجود" });

        if (dto.Code != null) customer.Code = dto.Code;
        if (dto.Name != null) customer.Name = dto.Name;
        if (dto.Phone != null) customer.Phone = dto.Phone;
        if (dto.Address != null) customer.Address = dto.Address;
        if (dto.Notes != null) customer.Notes = dto.Notes;

        await _db.SaveChangesAsync();
        return Ok(MapCustomer(customer));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _db.Customers
            .Include(c => c.Sales)
            .Include(c => c.Payments)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer == null)
            return NotFound(new { detail = "العميل غير موجود" });

        if (customer.Sales.Any() || customer.Payments.Any())
            return BadRequest(new { detail = "لا يمكن حذف العميل لأنه مرتبط بفواتير أو مدفوعات" });

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string> GenerateUniqueCode(string prefix, int length)
    {
        string code;
        do
        {
            code = prefix + GenerateHex(length);
        } while (await _db.Customers.AnyAsync(c => c.Code == code));
        return code;
    }

    private static string GenerateHex(int length)
    {
        var bytes = new byte[length / 2 + 1];
        Random.Shared.NextBytes(bytes);
        return Convert.ToHexString(bytes)[..length].ToUpper();
    }

    internal static CustomerDto MapCustomer(Customer c) => new CustomerDto
    {
        Id = c.Id,
        Code = c.Code,
        Name = c.Name,
        Phone = c.Phone,
        Address = c.Address,
        Notes = c.Notes,
        CurrentDebt = c.CurrentDebt,
        CreatedAt = c.CreatedAt
    };
}
