using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Categories;

public record DeleteCategoryCommand(int Id) : IRequest;

public class DeleteCategoryHandler : IRequestHandler<DeleteCategoryCommand>
{
    private readonly AppDbContext _db;

    public DeleteCategoryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task Handle(DeleteCategoryCommand request, CancellationToken ct)
    {
        var id = request.Id;
        var category = await _db.Categories.FindAsync([id], ct);
        if (category is null)
        {
            throw new NotFoundException("Категорія", id);
        }

        if (await _db.Products.AnyAsync(p => p.CategoryId == id, ct))
        {
            throw new ConflictException("Не можна видалити категорію, у якій є товари");
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }
}
