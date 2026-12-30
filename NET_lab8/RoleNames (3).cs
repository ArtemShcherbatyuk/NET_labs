using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Categories;

public record GetCategoriesQuery() : IRequest<List<CategoryDto>>;

public class GetCategoriesHandler : IRequestHandler<GetCategoriesQuery, List<CategoryDto>>
{
    private readonly AppDbContext _db;

    public GetCategoriesHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<CategoryDto>> Handle(GetCategoriesQuery request, CancellationToken ct)
    {
        return await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => c.ToDto())
            .ToListAsync(ct);
    }
}
