using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record CancelOrderCommand(int Id) : IRequest;

public class CancelOrderHandler : IRequestHandler<CancelOrderCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public CancelOrderHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(CancelOrderCommand request, CancellationToken ct)
    {
        var order = await OrderAccess.FindOrderAsync(_db, _user, request.Id, ct);
        OrderAccess.EnsureCanChangeStatus(order, [OrderStatus.New, OrderStatus.Confirmed], OrderStatus.Cancelled);

        // Залишок повертається лише для підтвердженого замовлення
        if (order.Status == OrderStatus.Confirmed)
        {
            var items = await _db.OrderItems
                .Include(i => i.Product)
                .Where(i => i.OrderId == order.Id)
                .ToListAsync(ct);
    
            foreach (var item in items)
            {
                item.Product.Stock += item.Quantity;
            }
        }

        order.Status = OrderStatus.Cancelled;
        await _db.SaveChangesAsync(ct); // статус і залишки зберігаються разом
    }
}
