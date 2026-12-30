using Shop.BLL.Common;
using System.ComponentModel.DataAnnotations;
using Shop.DAL.Entities;

namespace Shop.BLL.Dtos;

// Дані, які API віддає клієнту (є Id)
public record CategoryDto(int Id, string Name, string? Description);

public record ProductDto(
    int Id, int CategoryId, string Sku, string Name,
    string? Description, decimal Price, int Stock, bool IsActive);

// Дані, які API приймає від клієнта (Id немає)
public record SaveCategoryDto(
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Назва має містити 2-100 символів")] string Name,
    [StringLength(500, ErrorMessage = "Опис не довший за 500 символів")] string? Description);

public record SaveProductDto(
    [Range(1, int.MaxValue, ErrorMessage = "Вкажіть категорію")] int CategoryId,
    [RegularExpression("^[A-Z0-9-]{3,20}$", ErrorMessage = "Артикул: 3-20 символів A-Z, 0-9 або дефіс")] string Sku,
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Назва має містити 2-100 символів")] string Name,
    [StringLength(1000, ErrorMessage = "Опис не довший за 1000 символів")] string? Description,
    [Range(0.01, 1_000_000, ErrorMessage = "Ціна має бути більшою за 0")] decimal Price,
    [Range(0, int.MaxValue, ErrorMessage = "Залишок не може бути від'ємним")] int Stock,
    bool IsActive);

// Рядок таблиці товарів
public record ProductListItemDto(
    int Id, string CategoryName, string Sku, string Name, decimal Price, int Stock);

// Повна картка товару
public record ProductDetailsDto(
    int Id, int CategoryId, string CategoryName, string Sku, string Name,
    string? Description, decimal Price, int Stock, bool IsActive);

public class ProductQuery : PageQuery
{
    public int? CategoryId { get; set; }

    [StringLength(100)]
    public string? Search { get; set; }

    [RegularExpression("^(name|price)$", ErrorMessage = "sortBy: name або price")]
    public string? SortBy { get; set; }

    public bool Desc { get; set; }
}

// Ручний мапінг Entity -> DTO
public static class MappingExtensions
{
    public static CategoryDto ToDto(this Category c) =>
        new(c.Id, c.Name, c.Description);

    public static ProductDto ToDto(this Product p) =>
        new(p.Id, p.CategoryId, p.Sku, p.Name, p.Description, p.Price, p.Stock, p.IsActive);
}
