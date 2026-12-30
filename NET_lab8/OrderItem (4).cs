using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Categories;

public record GetCategoryByIdQuery(int Id) : IRequest<CategoryDto>;

public class GetCategoryByIdHandler : IRequestHandler<GetCategoryByIdQuery, CategoryDto>
{
    private readonly AppDbContext _db;

    public GetCategoryByIdHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CategoryDto> Handle(GetCategoryByIdQuery request, CancellationToken ct)
    {
        var id = request.Id;
        var category = await _db.Categories.FindAsync([id], ct);
        if (category is null)
        {
            throw new NotFoundException("Категорія", id);
        }

        return category.ToDto();
    }
}
