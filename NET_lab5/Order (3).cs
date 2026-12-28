using Shop.DAL.Entities;

namespace Shop.Api.Dtos;

// Дані, які API віддає клієнту (є Id)
public record CategoryDto(int Id, string Name, string? Description);

public record ProductDto(
    int Id, int CategoryId, string Sku, string Name,
    string? Description, decimal Price, int Stock, bool IsActive);

// Дані, які API приймає від клієнта (Id немає)
public record SaveCategoryDto(string Name, string? Description);

public record SaveProductDto(
    int CategoryId, string Sku, string Name,
    string? Description, decimal Price, int Stock, bool IsActive);

// Ручний мапінг Entity -> DTO
public static class MappingExtensions
{
    public static CategoryDto ToDto(this Category c) =>
        new(c.Id, c.Name, c.Description);

    public static ProductDto ToDto(this Product p) =>
        new(p.Id, p.CategoryId, p.Sku, p.Name, p.Description, p.Price, p.Stock, p.IsActive);
}
