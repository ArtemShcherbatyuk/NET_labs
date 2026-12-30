using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Categories;

public record GetCategoryProductsQuery(int Id) : IRequest<List<ProductDto>>;

public class GetCategoryProductsHandler : IRequestHandler<GetCategoryProductsQuery, List<ProductDto>>
{
    private readonly AppDbContext _db;

    public GetCategoryProductsHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ProductDto>> Handle(GetCategoryProductsQuery request, CancellationToken ct)
    {
        var id = request.Id;
        // Немає категорії - 404; є, але порожня - 200 і []
        if (!await _db.Categories.AnyAsync(c => c.Id == id, ct))
        {
            throw new NotFoundException("Категорія", id);
        }

        return await _db.Products
            .Where(p => p.CategoryId == id)
            .OrderBy(p => p.Price)
            .Select(p => p.ToDto())
            .ToListAsync(ct);
    }
}
