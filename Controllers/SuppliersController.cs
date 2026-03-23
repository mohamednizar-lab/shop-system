using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSystem.API.Data;
using ShopSystem.API.DTOs;
using ShopSystem.API.Models;

namespace ShopSystem.API.Controllers;

[ApiController]
[Route("suppliers")]
public class SuppliersController : ControllerBase
{
    private readonly AppDbContext _db;

    public SuppliersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<SupplierDto>>> GetAll([FromQuery] string? search)
    {
        var query = _db.Suppliers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(sup =>
                sup.Name.ToLower().Contains(s) ||
                sup.Code.ToLower().Contains(s) ||
                (sup.Phone != null && sup.Phone.ToLower().Contains(s)));
        }
        var suppliers = await query.OrderBy(s => s.Name).ToListAsync();
        return Ok(suppliers.Select(MapSupplier).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<SupplierDto>> Create([FromBody] SupplierCreateDto dto)
    {
        var code = dto.Code;
        if (string.IsNullOrWhiteSpace(code))
            code = await GenerateUniqueCode("SUP-", 6);

        var supplier = new Supplier
        {
            Code = code,
            Name = dto.Name,
            Phone = dto.Phone,
            Address = dto.Address,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };
        _db.Suppliers.Add(supplier);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = supplier.Id }, MapSupplier(supplier));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SupplierDto>> GetById(int id)
    {
        var supplier = await _db.Suppliers.FindAsync(id);
        if (supplier == null)
            return NotFound(new { detail = "المورد غير موجود" });
        return Ok(MapSupplier(supplier));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<SupplierDto>> Update(int id, [FromBody] SupplierUpdateDto dto)
    {
        var supplier = await _db.Suppliers.FindAsync(id);
        if (supplier == null)
            return NotFound(new { detail = "المورد غير موجود" });

        if (dto.Code != null) supplier.Code = dto.Code;
        if (dto.Name != null) supplier.Name = dto.Name;
        if (dto.Phone != null) supplier.Phone = dto.Phone;
        if (dto.Address != null) supplier.Address = dto.Address;
        if (dto.Notes != null) supplier.Notes = dto.Notes;

        await _db.SaveChangesAsync();
        return Ok(MapSupplier(supplier));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var supplier = await _db.Suppliers
            .Include(s => s.Purchases)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (supplier == null)
            return NotFound(new { detail = "المورد غير موجود" });

        if (supplier.Purchases.Any() || supplier.Payments.Any())
            return BadRequest(new { detail = "لا يمكن حذف المورد لأنه مرتبط بفواتير أو مدفوعات" });

        _db.Suppliers.Remove(supplier);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string> GenerateUniqueCode(string prefix, int length)
    {
        string code;
        do
        {
            code = prefix + GenerateHex(length);
        } while (await _db.Suppliers.AnyAsync(s => s.Code == code));
        return code;
    }

    private static string GenerateHex(int length)
    {
        var bytes = new byte[length / 2 + 1];
        Random.Shared.NextBytes(bytes);
        return Convert.ToHexString(bytes)[..length].ToUpper();
    }

    internal static SupplierDto MapSupplier(Supplier s) => new SupplierDto
    {
        Id = s.Id,
        Code = s.Code,
        Name = s.Name,
        Phone = s.Phone,
        Address = s.Address,
        Notes = s.Notes,
        CurrentBalance = s.CurrentBalance,
        CreatedAt = s.CreatedAt
    };
}
