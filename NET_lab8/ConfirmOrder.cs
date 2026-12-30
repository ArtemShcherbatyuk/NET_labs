using Shop.DAL.Entities;

namespace Shop.BLL.Common;

// Поточний користувач: BLL не знає про HTTP і токени
public interface ICurrentUser
{
    int UserId { get; }
    string Role { get; }
}

public static class CurrentUserExtensions
{
    public static bool IsStaff(this ICurrentUser user) =>
        user.Role is RoleNames.Staff or RoleNames.Admin;
}
