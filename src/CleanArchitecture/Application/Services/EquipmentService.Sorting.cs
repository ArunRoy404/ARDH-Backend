using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class EquipmentService
{
    private static IEnumerable<Equipment> SortRows(IEnumerable<Equipment> source, string? sortBy, string? sortDir, Dictionary<Guid, string> buildingMap)
    {
        var keys = new Dictionary<string, Func<Equipment, object?>>
        {
            ["name"] = x => x.Name,
            ["type"] = x => x.Type,
            ["building"] = x => buildingMap.GetValueOrDefault(x.BuildingId, "Unknown Building"),
            ["brand"] = x => x.Brand,
            ["status"] = x => x.Status
        };
        return ListSorting.Apply(source, sortBy, sortDir, keys, rows => rows.OrderByDescending(x => x.CreatedAt), x => x.Id, null, (x => x.CreatedAt, true));
    }
}
