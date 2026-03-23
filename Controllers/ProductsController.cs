using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSystem.API.Data;
using ShopSystem.API.DTOs;
using ShopSystem.API.Models;

namespace ShopSystem.API.Controllers;

[ApiController]
[Route("products")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ProductsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? categoryId)
    {
        var query = _db.Products.Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(s) ||
                p.Code.ToLower().Contains(s));
        }
        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        var products = await query.OrderBy(p => p.Name).ToListAsync();
        return Ok(products.Select(MapProduct).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create([FromBody] ProductCreateDto dto)
    {
        var code = dto.Code;
        if (string.IsNullOrWhiteSpace(code))
            code = await GenerateUniqueCode("PRD-", 8);

        var product = new Product
        {
            Code = code,
            Name = dto.Name,
            CategoryId = dto.CategoryId,
            BuyPrice = dto.BuyPrice,
            SellPrice = dto.SellPrice,
            StockQuantity = dto.StockQuantity,
            ImageUrl = dto.ImageUrl,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        var full = await _db.Products.Include(p => p.Category).FirstAsync(p => p.Id == product.Id);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, MapProduct(full));
    }

    [HttpPost("with-image")]
    public async Task<ActionResult<ProductDto>> CreateWithImage([FromForm] string name,
        [FromForm] int categoryId,
        [FromForm] double buyPrice,
        [FromForm] double sellPrice,
        [FromForm] double stockQuantity,
        [FromForm] string? code,
        [FromForm] string? notes,
        IFormFile? image)
    {
        var productCode = code;
        if (string.IsNullOrWhiteSpace(productCode))
            productCode = await GenerateUniqueCode("PRD-", 8);

        string? imageUrl = null;
        if (image != null)
            imageUrl = await SaveImage(image);

        var product = new Product
        {
            Code = productCode,
            Name = name,
            CategoryId = categoryId,
            BuyPrice = buyPrice,
            SellPrice = sellPrice,
            StockQuantity = stockQuantity,
            ImageUrl = imageUrl,
            Notes = notes,
            CreatedAt = DateTime.UtcNow
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        var full = await _db.Products.Include(p => p.Category).FirstAsync(p => p.Id == product.Id);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, MapProduct(full));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var product = await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
            return NotFound(new { detail = "المنتج غير موجود" });
        return Ok(MapProduct(product));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ProductDto>> Update(int id, [FromBody] ProductUpdateDto dto)
    {
        var product = await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
            return NotFound(new { detail = "المنتج غير موجود" });

        if (dto.Code != null) product.Code = dto.Code;
        if (dto.Name != null) product.Name = dto.Name;
        if (dto.CategoryId.HasValue) product.CategoryId = dto.CategoryId.Value;
        if (dto.BuyPrice.HasValue) product.BuyPrice = dto.BuyPrice.Value;
        if (dto.SellPrice.HasValue) product.SellPrice = dto.SellPrice.Value;
        if (dto.StockQuantity.HasValue) product.StockQuantity = dto.StockQuantity.Value;
        if (dto.ImageUrl != null) product.ImageUrl = dto.ImageUrl;
        if (dto.Notes != null) product.Notes = dto.Notes;

        await _db.SaveChangesAsync();

        var full = await _db.Products.Include(p => p.Category).FirstAsync(p => p.Id == product.Id);
        return Ok(MapProduct(full));
    }

    [HttpPut("{id}/image")]
    public async Task<ActionResult<ProductDto>> UpdateImage(int id, IFormFile image)
    {
        var product = await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
            return NotFound(new { detail = "المنتج غير موجود" });

        // Delete old image if exists
        if (!string.IsNullOrEmpty(product.ImageUrl))
        {
            var oldPath = Path.Combine(_env.WebRootPath, "uploads",
                Path.GetFileName(product.ImageUrl));
            if (System.IO.File.Exists(oldPath))
                System.IO.File.Delete(oldPath);
        }

        product.ImageUrl = await SaveImage(image);
        await _db.SaveChangesAsync();

        var full = await _db.Products.Include(p => p.Category).FirstAsync(p => p.Id == product.Id);
        return Ok(MapProduct(full));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products
            .Include(p => p.SaleItems)
            .Include(p => p.PurchaseItems)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
            return NotFound(new { detail = "المنتج غير موجود" });

        if (product.SaleItems.Any() || product.PurchaseItems.Any())
            return BadRequest(new { detail = "لا يمكن حذف المنتج لأنه مرتبط بفواتير" });

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string> GenerateUniqueCode(string prefix, int length)
    {
        string code;
        do
        {
            code = prefix + GenerateHex(length);
        } while (await _db.Products.AnyAsync(p => p.Code == code));
        return code;
    }

    private static string GenerateHex(int length)
    {
        var bytes = new byte[length / 2 + 1];
        Random.Shared.NextBytes(bytes);
        return Convert.ToHexString(bytes)[..length].ToUpper();
    }

    private async Task<string> SaveImage(IFormFile image)
    {
        var uploadsPath = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploadsPath);
        var ext = Path.GetExtension(image.FileName);
        var fileName = $"{Guid.NewGuid()}{ext}";
        var filePath = Path.Combine(uploadsPath, fileName);
        using var stream = new FileStream(filePath, FileMode.Create);
        await image.CopyToAsync(stream);
        return $"/static/uploads/{fileName}";
    }

    internal static ProductDto MapProduct(Product p) => new ProductDto
    {
        Id = p.Id,
        Code = p.Code,
        Name = p.Name,
        CategoryId = p.CategoryId,
        Category = p.Category != null ? CategoriesController.MapCategory(p.Category) : null,
        BuyPrice = p.BuyPrice,
        SellPrice = p.SellPrice,
        StockQuantity = p.StockQuantity,
        ImageUrl = p.ImageUrl,
        Notes = p.Notes,
        CreatedAt = p.CreatedAt
    };
}
