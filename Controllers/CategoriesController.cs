using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSystem.API.Data;
using ShopSystem.API.DTOs;
using ShopSystem.API.Models;

namespace ShopSystem.API.Controllers;

[ApiController]
[Route("categories")]
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _db;

    public CategoriesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll()
    {
        var categories = await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => MapCategory(c))
            .ToListAsync();
        return Ok(categories);
    }

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] CategoryCreateDto dto)
    {
        var exists = await _db.Categories.AnyAsync(c => c.Name == dto.Name);
        if (exists)
            return BadRequest(new { detail = "اسم الفئة موجود مسبقاً" });

        var category = new Category
        {
            Name = dto.Name,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, MapCategory(category));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CategoryDto>> GetById(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null)
            return NotFound(new { detail = "الفئة غير موجودة" });
        return Ok(MapCategory(category));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<CategoryDto>> Update(int id, [FromBody] CategoryUpdateDto dto)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null)
            return NotFound(new { detail = "الفئة غير موجودة" });

        if (dto.Name != null && dto.Name != category.Name)
        {
            var exists = await _db.Categories.AnyAsync(c => c.Name == dto.Name && c.Id != id);
            if (exists)
                return BadRequest(new { detail = "اسم الفئة موجود مسبقاً" });
            category.Name = dto.Name;
        }
        if (dto.Notes != null) category.Notes = dto.Notes;

        await _db.SaveChangesAsync();
        return Ok(MapCategory(category));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
        if (category == null)
            return NotFound(new { detail = "الفئة غير موجودة" });

        if (category.Products.Any())
            return BadRequest(new { detail = "لا يمكن حذف الفئة لأنها تحتوي على منتجات" });

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    internal static CategoryDto MapCategory(Category c) => new CategoryDto
    {
        Id = c.Id,
        Name = c.Name,
        Notes = c.Notes,
        CreatedAt = c.CreatedAt
    };
}
