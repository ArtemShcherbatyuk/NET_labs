using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Customers;

public record GetCustomersQuery(PageQuery Query) : IRequest<PagedResult<CustomerListItemDto>>;

public class GetCustomersHandler : IRequestHandler<GetCustomersQuery, PagedResult<CustomerListItemDto>>
{
    private readonly AppDbContext _db;

    public GetCustomersHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<CustomerListItemDto>> Handle(GetCustomersQuery request, CancellationToken ct)
    {
        var query = request.Query;
        return await _db.Customers
            .OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Select(c => new CustomerListItemDto(
                c.Id, c.FullName, c.User != null ? c.User.Email : null, c.Phone, c.Orders.Count))
            .ToPagedResultAsync(query, ct);
    }
}
