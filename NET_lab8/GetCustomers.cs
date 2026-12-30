namespace Shop.BLL.Dtos;

// CustomerId і FullName дорівнюють null для Staff і Admin
public record MeDto(int UserId, string Email, string Role, int? CustomerId, string? FullName);
