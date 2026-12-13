using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class TenantService
{
    private async Task<IEnumerable<Tenant>> SortRows(IEnumerable<Tenant> source, string? sortBy, string? sortDir)
    {
        var names = new Dictionary<Guid, string?>();
        var keys = new Dictionary<string, Func<Tenant, object?>>
        {
            ["name"] = x => x.FullName,
            ["phone"] = x => x.Phone,
            ["building"] = x => names.GetValueOrDefault(x.BuildingId, "Unknown Building"),
            ["flat"] = x => names.GetValueOrDefault(x.ApartmentId, "Unknown Flat"),
            ["moveIn"] = x => x.MoveInDate,
            ["rent"] = x => x.MonthlyRent,
            ["status"] = x => x.Status.ToString()
        };
        ListSorting.Validate(sortBy, sortDir, keys.Keys);
        if (sortBy == null) return source;
        var rows = source.ToList();
        if (ListSorting.IsKey(sortBy, "building"))
        {
            var ids = rows.Select(x => x.BuildingId).Distinct().ToList();
            var related = await _unitOfWork.BuildingRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)x.BuildingName);
        }
        if (ListSorting.IsKey(sortBy, "flat"))
        {
            var ids = rows.Select(x => x.ApartmentId).Distinct().ToList();
            var related = await _unitOfWork.ApartmentRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)x.FlatNumber);
        }
        return ListSorting.Apply(rows, sortBy, sortDir, keys, rows => rows, x => x.Id,
            new[] { "flat" });
    }
}
