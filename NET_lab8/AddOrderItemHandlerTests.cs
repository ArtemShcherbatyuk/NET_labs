using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Products;

public record DeleteProductCommand(int Id) : IRequest;

public class DeleteProductHandler : IRequestHandler<DeleteProductCommand>
{
    private readonly AppDbContext _db;

    public DeleteProductHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task Handle(DeleteProductCommand request, CancellationToken ct)
    {
        var id = request.Id;
        var product = await _db.Products.FindAsync([id], ct);
        if (product is null)
        {
            throw new NotFoundException("Товар", id);
        }

        if (await _db.OrderItems.AnyAsync(i => i.ProductId == id, ct))
        {
            throw new ConflictException("Не можна видалити товар, який є в замовленнях");
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
    }
}
