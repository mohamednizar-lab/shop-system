namespace ShopSystem.API.DTOs;

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CategoryCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class CategoryUpdateDto
{
    public string? Name { get; set; }
    public string? Notes { get; set; }
}
