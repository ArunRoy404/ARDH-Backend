using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class MaintenanceRequestService
{
    private static IEnumerable<MaintenanceRequest> SortRows(IEnumerable<MaintenanceRequest> source, string? sortBy, string? sortDir, Dictionary<Guid, string> buildingMap, Dictionary<Guid, string> apartmentMap, Dictionary<Guid, (string Name, string CompanyName)> vendorMap)
    {
        var keys = new Dictionary<string, Func<MaintenanceRequest, object?>>
        {
            ["title"] = x => x.Title,
            ["category"] = x => x.Category,
            ["building"] = x => buildingMap.GetValueOrDefault(x.BuildingId, "Unknown Building"),
            ["flat"] = x => x.ApartmentId.HasValue ? apartmentMap.GetValueOrDefault(x.ApartmentId.Value) : null,
            ["priority"] = x => x.Priority.ToString(),
            ["vendor"] = x => x.VendorId.HasValue && vendorMap.TryGetValue(x.VendorId.Value, out var v) ? (string.IsNullOrEmpty(v.CompanyName) ? v.Name : v.CompanyName) : null,
            ["status"] = x => x.Status.ToString()
        };
        return ListSorting.Apply(source, sortBy, sortDir, keys, rows => rows.OrderByDescending(x => x.CreatedAt), x => x.Id, new[] { "flat" }, (x => x.CreatedAt, true));
    }
}
