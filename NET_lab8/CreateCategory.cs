using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record GetOrderByIdQuery(int Id) : IRequest<OrderDetailsDto>;

public class GetOrderByIdHandler : IRequestHandler<GetOrderByIdQuery, OrderDetailsDto>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public GetOrderByIdHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<OrderDetailsDto> Handle(GetOrderByIdQuery request, CancellationToken ct)
    {
        var order = await OrderAccess.LoadDetailsAsync(_db, request.Id, ct)
            ?? throw new NotFoundException("Замовлення", request.Id);
        await OrderAccess.EnsureOwnerAsync(_db, _user, order.CustomerId, ct);
        return order;
    }
}
