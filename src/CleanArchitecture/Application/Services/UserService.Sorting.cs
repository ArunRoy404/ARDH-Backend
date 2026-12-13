using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class UserService
{
    private static IEnumerable<User> SortRows(IEnumerable<User> source, string? sortBy, string? sortDir)
    {
        var keys = new Dictionary<string, Func<User, object?>>
        {
            ["name"] = x => x.Name,
            ["phone"] = x => x.Phone,
            ["email"] = x => x.Email,
            ["city"] = x => x.Address,
            ["role"] = x => x.Role.ToString(),
            ["receiveEmailNotifications"] = x => x.ReceiveEmailNotifications,
            ["status"] = x => x.IsActive ? "Active" : "Inactive"
        };
        return ListSorting.Apply(source, sortBy, sortDir, keys, rows => rows, x => x.Id);
    }
}
