using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class OwnerService
{
    private static IEnumerable<Owner> SortRows(IEnumerable<Owner> source, string? sortBy, string? sortDir)
    {
        var keys = new Dictionary<string, Func<Owner, object?>>
        {
            ["fullName"] = x => x.FullName,
            ["phone"] = x => x.Phone,
            ["email"] = x => x.Email,
            ["city"] = x => x.City,
            ["status"] = x => x.Status.ToString()
        };
        return ListSorting.Apply(source, sortBy, sortDir, keys, rows => rows, x => x.Id);
    }
}
