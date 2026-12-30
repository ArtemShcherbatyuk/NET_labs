using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record CreateOrderCommand(CreateOrderDto Dto) : IRequest<OrderDetailsDto>;

public class CreateOrderHandler : IRequestHandler<CreateOrderCommand, OrderDetailsDto>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly TimeProvider _time;

    public CreateOrderHandler(AppDbContext db, ICurrentUser user, TimeProvider time)
    {
        _db = db;
        _user = user;
        _time = time;
    }

    public async Task<OrderDetailsDto> Handle(CreateOrderCommand request, CancellationToken ct)
    {
        var customerId = await OrderAccess.GetOwnCustomerIdAsync(_db, _user, ct)
            ?? request.Dto.CustomerId
            ?? throw new ValidationException("Вкажіть клієнта (customerId)");

        if (!await _db.Customers.AnyAsync(c => c.Id == customerId, ct))
        {
            throw new NotFoundException("Клієнт", customerId);
        }

        var order = new Order
        {
            CustomerId = customerId,
            CreatedAt = _time.GetUtcNow().UtcDateTime,
            Status = OrderStatus.New,
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        return (await OrderAccess.LoadDetailsAsync(_db, order.Id, ct))!;
    }
}
