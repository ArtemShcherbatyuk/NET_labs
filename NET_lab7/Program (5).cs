using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Api.Dtos;
using Shop.Api.Errors;
using Shop.Api.Extensions;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    public OrdersController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/orders?status=New&customerId=1&page=1
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetAll(
        [FromQuery] OrderQuery query, CancellationToken ct)
    {
        // Customer бачить лише свої замовлення, його фільтр customerId не діє
        var ownId = await GetOwnCustomerIdAsync(ct);
        return await QueryOrdersAsync(query, ownId ?? query.CustomerId, ct);
    }

    // GET /api/me/orders
    [HttpGet("/api/me/orders")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetMine(
        [FromQuery] OrderQuery query, CancellationToken ct)
    {
        var customerId = await FindCurrentCustomerIdAsync(ct);
        if (customerId is null) // у Staff і Admin профілю немає
        {
            return new PagedResult<OrderListItemDto>([], query.Page, query.PageSize, 0);
        }

        return await QueryOrdersAsync(query, customerId, ct);
    }

    // GET /api/customers/2/orders
    [HttpGet("/api/customers/{customerId:int}/orders")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetByCustomer(
        int customerId, [FromQuery] OrderQuery query, CancellationToken ct)
    {
        if (!await _db.Customers.AnyAsync(c => c.Id == customerId, ct))
        {
            throw new NotFoundException("Клієнт", customerId);
        }

        return await QueryOrdersAsync(query, customerId, ct);
    }

    // GET /api/orders/5
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var order = await LoadDetailsAsync(id, ct) ?? throw new NotFoundException("Замовлення", id);
        await EnsureOwnerAsync(order.CustomerId, ct);
        return order;
    }

    // POST /api/orders
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsDto>> Create(CreateOrderDto dto, CancellationToken ct)
    {
        // Для Customer профіль береться з токена, поле з тіла ігнорується
        var customerId = await GetOwnCustomerIdAsync(ct) ?? dto.CustomerId;
        if (customerId is null)
        {
            ModelState.AddModelError(nameof(dto.CustomerId), "Вкажіть клієнта");
            return ValidationProblem();
        }

        if (!await _db.Customers.AnyAsync(c => c.Id == customerId, ct))
        {
            throw new NotFoundException("Клієнт", customerId);
        }

        var order = new Order
        {
            CustomerId = customerId.Value,
            CreatedAt = DateTime.UtcNow,
            Status = OrderStatus.New,
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, await LoadDetailsAsync(order.Id, ct));
    }

    // POST /api/orders/5/items
    [HttpPost("{id:int}/items")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderItemDto>> AddItem(int id, AddOrderItemDto dto, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        EnsureItemsEditable(order);

        var product = await _db.Products.FindAsync([dto.ProductId], ct)
            ?? throw new NotFoundException("Товар", dto.ProductId);

        // Один товар може бути в замовленні лише одним рядком
        if (await _db.OrderItems.AnyAsync(i => i.OrderId == id && i.ProductId == dto.ProductId, ct))
        {
            throw new ConflictException("Цей товар уже є в замовленні, змініть кількість у позиції");
        }

        var item = new OrderItem
        {
            OrderId = order.Id,
            ProductId = product.Id,
            Quantity = dto.Quantity,
            UnitPrice = product.Price, // ціна фіксується на момент додавання
        };
        _db.OrderItems.Add(item);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = order.Id },
            new OrderItemDto(item.Id, product.Id, product.Name, item.Quantity,
                item.UnitPrice, item.Quantity * item.UnitPrice));
    }

    // PUT /api/orders/5/items/12
    [HttpPut("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateItem(int id, int lineId, UpdateOrderItemDto dto, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        EnsureItemsEditable(order);

        var item = await FindItemAsync(order.Id, lineId, ct);
        item.Quantity = dto.Quantity;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/orders/5/items/12
    [HttpDelete("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveItem(int id, int lineId, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        EnsureItemsEditable(order);

        var item = await FindItemAsync(order.Id, lineId, ct);
        _db.OrderItems.Remove(item);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // New -> Confirmed
    [HttpPost("{id:int}/confirm")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Confirm(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, [OrderStatus.New], OrderStatus.Confirmed, ct);

    // Confirmed -> Shipped
    [HttpPost("{id:int}/ship")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Ship(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, [OrderStatus.Confirmed], OrderStatus.Shipped, ct);

    // New або Confirmed -> Cancelled
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Cancel(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, [OrderStatus.New, OrderStatus.Confirmed], OrderStatus.Cancelled, ct);

    // ---- Допоміжні методи ----

    private async Task<PagedResult<OrderListItemDto>> QueryOrdersAsync(
        OrderQuery query, int? customerId, CancellationToken ct)
    {
        IQueryable<Order> orders = _db.Orders;

        if (query.Status is not null)
        {
            orders = orders.Where(o => o.Status == query.Status);
        }

        if (customerId is not null)
        {
            orders = orders.Where(o => o.CustomerId == customerId);
        }

        orders = query.Desc
            ? orders.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            : orders.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id);

        return await orders
            .Select(o => new OrderListItemDto(
                o.Id, o.Customer.FullName, o.CreatedAt, o.Status,
                o.Items.Count,
                o.Items.Sum(i => i.Quantity * i.UnitPrice)))
            .ToPagedResultAsync(query, ct);
    }

    private async Task<int?> FindCurrentCustomerIdAsync(CancellationToken ct)
    {
        var userId = User.GetUserId();
        return await _db.Customers
            .Where(c => c.UserId == userId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(ct);
    }

    // null: без обмежень (Staff, Admin); інакше id профілю клієнта
    private async Task<int?> GetOwnCustomerIdAsync(CancellationToken ct)
    {
        if (User.IsStaff())
        {
            return null;
        }

        return await FindCurrentCustomerIdAsync(ct)
            ?? throw new ForbiddenException("Обліковий запис не має профілю клієнта");
    }

    private async Task EnsureOwnerAsync(int customerId, CancellationToken ct)
    {
        var ownId = await GetOwnCustomerIdAsync(ct);
        if (ownId is not null && ownId != customerId)
        {
            throw new ForbiddenException("Замовлення належить іншому клієнту");
        }
    }

    private async Task<OrderDetailsDto?> LoadDetailsAsync(int id, CancellationToken ct)
    {
        return await _db.Orders
            .Where(o => o.Id == id)
            .Select(o => new OrderDetailsDto(
                o.Id, o.CustomerId, o.Customer.FullName, o.CreatedAt, o.Status,
                o.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(i.Id, i.ProductId, i.Product.Name,
                        i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice))
                    .ToList(),
                o.Items.Sum(i => i.Quantity * i.UnitPrice)))
            .FirstOrDefaultAsync(ct);
    }

    private async Task<Order> FindOrderAsync(int id, CancellationToken ct)
    {
        var order = await _db.Orders.FindAsync([id], ct)
            ?? throw new NotFoundException("Замовлення", id);
        await EnsureOwnerAsync(order.CustomerId, ct);
        return order;
    }

    // Позиція шукається за парою (замовлення, позиція)
    private async Task<OrderItem> FindItemAsync(int orderId, int lineId, CancellationToken ct)
    {
        return await _db.OrderItems.FirstOrDefaultAsync(i => i.Id == lineId && i.OrderId == orderId, ct)
            ?? throw new NotFoundException("Позиція замовлення", lineId);
    }

    private static void EnsureItemsEditable(Order order)
    {
        if (order.Status != OrderStatus.New)
        {
            throw new ConflictException(
                $"Позиції можна змінювати лише в статусі New, поточний статус: {order.Status}");
        }
    }

    private async Task<IActionResult> ChangeStatusAsync(
        int id, OrderStatus[] allowedFrom, OrderStatus to, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        if (!allowedFrom.Contains(order.Status))
        {
            throw new ConflictException($"Перехід {order.Status} -> {to} недопустимий");
        }

        order.Status = to;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
