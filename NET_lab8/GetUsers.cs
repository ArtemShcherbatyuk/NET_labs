using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record UpdateOrderItemCommand(int OrderId, int LineId, UpdateOrderItemDto Dto) : IRequest;

public class UpdateOrderItemHandler : IRequestHandler<UpdateOrderItemCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public UpdateOrderItemHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(UpdateOrderItemCommand request, CancellationToken ct)
    {
        var order = await OrderAccess.FindOrderAsync(_db, _user, request.OrderId, ct);
        OrderAccess.EnsureItemsEditable(order);
        var item = await OrderAccess.FindItemAsync(_db, order.Id, request.LineId, ct);

        var product = (await _db.Products.FindAsync([item.ProductId], ct))!;
        OrderAccess.EnsureEnoughStock(product, request.Dto.Quantity);

        item.Quantity = request.Dto.Quantity;
        await _db.SaveChangesAsync(ct);
    }
}
