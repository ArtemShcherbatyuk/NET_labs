using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record RemoveOrderItemCommand(int OrderId, int LineId) : IRequest;

public class RemoveOrderItemHandler : IRequestHandler<RemoveOrderItemCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public RemoveOrderItemHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(RemoveOrderItemCommand request, CancellationToken ct)
    {
        var order = await OrderAccess.FindOrderAsync(_db, _user, request.OrderId, ct);
        OrderAccess.EnsureItemsEditable(order);
        var item = await OrderAccess.FindItemAsync(_db, order.Id, request.LineId, ct);

        _db.OrderItems.Remove(item);
        await _db.SaveChangesAsync(ct);
    }
}
