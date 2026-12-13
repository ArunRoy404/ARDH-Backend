using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class VendorService
{
    private static IEnumerable<Vendor> SortRows(IEnumerable<Vendor> source, string? sortBy, string? sortDir)
    {
        var keys = new Dictionary<string, Func<Vendor, object?>>
        {
            ["name"] = x => x.Name,
            ["company"] = x => x.CompanyName,
            ["phone"] = x => x.Phone,
            ["service"] = x => x.VendorType,
            ["status"] = x => x.Status.ToString()
        };
        return ListSorting.Apply(source, sortBy, sortDir, keys, rows => rows.OrderByDescending(x => x.CreatedAt), x => x.Id, null, (x => x.CreatedAt, true));
    }
}
