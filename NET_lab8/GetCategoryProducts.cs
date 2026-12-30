using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record AddOrderItemCommand(int OrderId, AddOrderItemDto Dto) : IRequest<OrderItemDto>;

public class AddOrderItemHandler : IRequestHandler<AddOrderItemCommand, OrderItemDto>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public AddOrderItemHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<OrderItemDto> Handle(AddOrderItemCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        var order = await OrderAccess.FindOrderAsync(_db, _user, request.OrderId, ct);
        OrderAccess.EnsureItemsEditable(order);

        var product = await _db.Products.FindAsync([dto.ProductId], ct)
            ?? throw new NotFoundException("Товар", dto.ProductId);

        // Один товар може бути в замовленні лише одним рядком
        if (await _db.OrderItems.AnyAsync(i => i.OrderId == order.Id && i.ProductId == dto.ProductId, ct))
        {
            throw new ConflictException("Цей товар уже є в замовленні, змініть кількість у позиції");
        }

        OrderAccess.EnsureEnoughStock(product, dto.Quantity);

        var item = new OrderItem
        {
            OrderId = order.Id,
            ProductId = product.Id,
            Quantity = dto.Quantity,
            UnitPrice = product.Price, // ціна фіксується на момент додавання
        };
        _db.OrderItems.Add(item);
        await _db.SaveChangesAsync(ct);

        return new OrderItemDto(item.Id, product.Id, product.Name, item.Quantity,
            item.UnitPrice, item.Quantity * item.UnitPrice);
    }
}
