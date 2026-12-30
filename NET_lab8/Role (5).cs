using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Categories;

public record CreateCategoryCommand(SaveCategoryDto Dto) : IRequest<CategoryDto>;

public class CreateCategoryHandler : IRequestHandler<CreateCategoryCommand, CategoryDto>
{
    private readonly AppDbContext _db;

    public CreateCategoryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CategoryDto> Handle(CreateCategoryCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        if (await _db.Categories.AnyAsync(c => c.Name == dto.Name, ct))
        {
            throw new ConflictException($"Категорія «{dto.Name}» уже існує");
        }

        var category = new Category { Name = dto.Name, Description = dto.Description };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);

        return category.ToDto();
    }
}
