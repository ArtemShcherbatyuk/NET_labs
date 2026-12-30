using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Features.Orders;

// Спільні перевірки для обробників замовлень
internal static class OrderAccess
{
    public static Task<int?> FindCurrentCustomerIdAsync(AppDbContext db, ICurrentUser user, CancellationToken ct) =>
        db.Customers
            .Where(c => c.UserId == user.UserId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(ct);

    // null: без обмежень (Staff, Admin); інакше id профілю клієнта
    public static async Task<int?> GetOwnCustomerIdAsync(AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (user.IsStaff())
        {
            return null;
        }

        return await FindCurrentCustomerIdAsync(db, user, ct)
            ?? throw new ForbiddenException("Обліковий запис не має профілю клієнта");
    }

    public static async Task EnsureOwnerAsync(AppDbContext db, ICurrentUser user, int customerId, CancellationToken ct)
    {
        var ownId = await GetOwnCustomerIdAsync(db, user, ct);
        if (ownId is not null && ownId != customerId)
        {
            throw new ForbiddenException("Замовлення належить іншому клієнту");
        }
    }

    // 404, якщо замовлення немає; 403, якщо воно чуже
    public static async Task<Order> FindOrderAsync(AppDbContext db, ICurrentUser user, int id, CancellationToken ct)
    {
        var order = await db.Orders.FindAsync([id], ct)
            ?? throw new NotFoundException("Замовлення", id);
        await EnsureOwnerAsync(db, user, order.CustomerId, ct);
        return order;
    }

    public static async Task<OrderItem> FindItemAsync(AppDbContext db, int orderId, int lineId, CancellationToken ct) =>
        await db.OrderItems.FirstOrDefaultAsync(i => i.Id == lineId && i.OrderId == orderId, ct)
            ?? throw new NotFoundException("Позиція замовлення", lineId);

    public static void EnsureItemsEditable(Order order)
    {
        if (order.Status != OrderStatus.New)
        {
            throw new ConflictException(
                $"Позиції можна змінювати лише в статусі New, поточний статус: {order.Status}");
        }
    }

    public static void EnsureCanChangeStatus(Order order, OrderStatus[] allowedFrom, OrderStatus to)
    {
        if (!allowedFrom.Contains(order.Status))
        {
            throw new ConflictException($"Перехід {order.Status} -> {to} недопустимий");
        }
    }

    // Правило: кількість не більша за залишок
    public static void EnsureEnoughStock(Product product, int quantity)
    {
        if (quantity > product.Stock)
        {
            throw new BusinessRuleException(
                $"Залишок товару \"{product.Name}\": {product.Stock}, запитано {quantity}");
        }
    }

    public static async Task<PagedResult<OrderListItemDto>> QueryOrdersAsync(
        AppDbContext db, OrderQuery query, int? customerId, CancellationToken ct)
    {
        IQueryable<Order> orders = db.Orders;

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

    public static async Task<OrderDetailsDto?> LoadDetailsAsync(AppDbContext db, int id, CancellationToken ct)
    {
        return await db.Orders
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
}
