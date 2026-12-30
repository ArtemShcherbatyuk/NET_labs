using Shop.BLL.Common;
using System.ComponentModel.DataAnnotations;
using Shop.DAL.Entities;

namespace Shop.BLL.Dtos;

public record OrderListItemDto(
    int Id, string CustomerName, DateTime CreatedAt, OrderStatus Status,
    int ItemsCount, decimal Total);

public record OrderItemDto(
    int Id, int ProductId, string ProductName, int Quantity,
    decimal UnitPrice, decimal LineTotal);

public record OrderDetailsDto(
    int Id, int CustomerId, string CustomerName, DateTime CreatedAt,
    OrderStatus Status, List<OrderItemDto> Items, decimal Total);

public class OrderQuery : PageQuery
{
    public OrderStatus? Status { get; set; }
    public int? CustomerId { get; set; }
    public bool Desc { get; set; } = true; // спочатку нові
}

public record CreateOrderDto(
    [Range(1, int.MaxValue, ErrorMessage = "Вкажіть клієнта")] int? CustomerId); // обов'язковий лише для Staff і Admin

public record AddOrderItemDto(
    [Range(1, int.MaxValue, ErrorMessage = "Вкажіть товар")] int ProductId,
    [Range(1, 100, ErrorMessage = "Кількість від 1 до 100")] int Quantity);

public record UpdateOrderItemDto(
    [Range(1, 100, ErrorMessage = "Кількість від 1 до 100")] int Quantity);
