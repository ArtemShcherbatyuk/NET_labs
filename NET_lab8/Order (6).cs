using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Products;

public record UpdateProductCommand(int Id, SaveProductDto Dto) : IRequest;

public class UpdateProductHandler : IRequestHandler<UpdateProductCommand>
{
    private readonly AppDbContext _db;

    public UpdateProductHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task Handle(UpdateProductCommand request, CancellationToken ct)
    {
        var id = request.Id;
        var dto = request.Dto;
        var product = await _db.Products.FindAsync([id], ct);
        if (product is null)
        {
            throw new NotFoundException("Товар", id);
        }

        if (!await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId, ct))
        {
            throw new NotFoundException("Категорія", dto.CategoryId);
        }

        // Сам товар, який змінюємо, з перевірки виключаємо
        if (await _db.Products.AnyAsync(p => p.Sku == dto.Sku && p.Id != id, ct))
        {
            throw new ConflictException($"Товар з артикулом {dto.Sku} уже існує");
        }

        product.CategoryId = dto.CategoryId;
        product.Sku = dto.Sku;
        product.Name = dto.Name;
        product.Description = dto.Description;
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.IsActive = dto.IsActive;
        await _db.SaveChangesAsync(ct);
    }
}
