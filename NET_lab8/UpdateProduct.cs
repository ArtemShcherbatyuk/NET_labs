using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

public record GetOrdersQuery(OrderQuery Query, bool OnlyMine = false) : IRequest<PagedResult<OrderListItemDto>>;

public class GetOrdersHandler : IRequestHandler<GetOrdersQuery, PagedResult<OrderListItemDto>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _user;

    public GetOrdersHandler(AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<PagedResult<OrderListItemDto>> Handle(GetOrdersQuery request, CancellationToken ct)
    {
        var query = request.Query;

        if (request.OnlyMine)
        {
            var myId = await OrderAccess.FindCurrentCustomerIdAsync(_db, _user, ct);
            return myId is null
                ? new PagedResult<OrderListItemDto>([], query.Page, query.PageSize, 0)
                : await OrderAccess.QueryOrdersAsync(_db, query, myId, ct);
        }

        var ownId = await OrderAccess.GetOwnCustomerIdAsync(_db, _user, ct);
        return await OrderAccess.QueryOrdersAsync(_db, query, ownId ?? query.CustomerId, ct);
    }
}
