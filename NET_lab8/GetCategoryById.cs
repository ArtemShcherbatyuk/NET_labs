using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record ConfirmOrderCommand(int Id) : IRequest;

public class ConfirmOrderHandler : IRequestHandler<ConfirmOrderCommand>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public ConfirmOrderHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task Handle(ConfirmOrderCommand request, CancellationToken ct)
    {
        var order = await OrderAccess.FindOrderAsync(_db, _user, request.Id, ct);
        OrderAccess.EnsureCanChangeStatus(order, [OrderStatus.New], OrderStatus.Confirmed);

        var items = await _db.OrderItems
            .Include(i => i.Product)
            .Where(i => i.OrderId == order.Id)
            .ToListAsync(ct);

        if (items.Count == 0)
        {
            throw new BusinessRuleException("Порожнє замовлення не можна підтвердити");
        }

        // Залишок міг змінитися після додавання позиції
        foreach (var item in items)
        {
            OrderAccess.EnsureEnoughStock(item.Product, item.Quantity);
            item.Product.Stock -= item.Quantity;
        }

        order.Status = OrderStatus.Confirmed;
        await _db.SaveChangesAsync(ct); // статус і залишки зберігаються разом
    }
}
