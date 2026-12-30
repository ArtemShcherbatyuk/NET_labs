using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record ShipOrderCommand(int Id) : IRequest;

public class ShipOrderHandler : IRequestHandler<ShipOrderCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public ShipOrderHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(ShipOrderCommand request, CancellationToken ct)
    {
        var order = await OrderAccess.FindOrderAsync(_db, _user, request.Id, ct);
        OrderAccess.EnsureCanChangeStatus(order, [OrderStatus.Confirmed], OrderStatus.Shipped);

        order.Status = OrderStatus.Shipped;
        await _db.SaveChangesAsync(ct); // статус і залишки зберігаються разом
    }
}
