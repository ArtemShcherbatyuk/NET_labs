using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record GetCustomerOrdersQuery(int CustomerId, OrderQuery Query) : IRequest<PagedResult<OrderListItemDto>>;

public class GetCustomerOrdersHandler : IRequestHandler<GetCustomerOrdersQuery, PagedResult<OrderListItemDto>>
{
    private readonly AppDbContext _db;

    public GetCustomerOrdersHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<OrderListItemDto>> Handle(GetCustomerOrdersQuery request, CancellationToken ct)
    {
        if (!await _db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct))
        {
            throw new NotFoundException("Клієнт", request.CustomerId);
        }

        return await OrderAccess.QueryOrdersAsync(_db, request.Query, request.CustomerId, ct);
    }
}
