using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Categories;

public record UpdateCategoryCommand(int Id, SaveCategoryDto Dto) : IRequest;

public class UpdateCategoryHandler : IRequestHandler<UpdateCategoryCommand>
{
    private readonly AppDbContext _db;

    public UpdateCategoryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task Handle(UpdateCategoryCommand request, CancellationToken ct)
    {
        var id = request.Id;
        var dto = request.Dto;
        var category = await _db.Categories.FindAsync([id], ct);
        if (category is null)
        {
            throw new NotFoundException("Категорія", id);
        }

        if (await _db.Categories.AnyAsync(c => c.Name == dto.Name && c.Id != id, ct))
        {
            throw new ConflictException($"Категорія «{dto.Name}» уже існує");
        }

        category.Name = dto.Name;
        category.Description = dto.Description;
        await _db.SaveChangesAsync(ct);
    }
}
