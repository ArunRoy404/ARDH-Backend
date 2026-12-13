using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class ApartmentService
{
    private async Task<IEnumerable<Apartment>> SortRows(IEnumerable<Apartment> source, string? sortBy, string? sortDir)
    {
        var names = new Dictionary<Guid, string?>();
        var keys = new Dictionary<string, Func<Apartment, object?>>
        {
            ["flatNumber"] = x => x.FlatNumber,
            ["nestawayId"] = x => x.NestawayId,
            ["apartmentType"] = x => x.ApartmentType,
            ["floor"] = x => x.Floor,
            ["currentTenantName"] = x => x.CurrentTenantId.HasValue ? names.GetValueOrDefault(x.CurrentTenantId.Value) : null,
            ["expectedRent"] = x => x.ExpectedRent,
            ["status"] = x => x.CurrentTenantId.HasValue ? "Occupied" : "Vacant"
        };
        ListSorting.Validate(sortBy, sortDir, keys.Keys);
        if (sortBy == null) return source;
        var rows = source.ToList();
        if (ListSorting.IsKey(sortBy, "currentTenantName"))
        {
            var ids = rows.Where(x => x.CurrentTenantId.HasValue).Select(x => x.CurrentTenantId!.Value).Distinct().ToList();
            var related = await _unitOfWork.TenantRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)x.FullName);
        }
        return ListSorting.Apply(rows, sortBy, sortDir, keys, rows => rows, x => x.Id,
            new[] { "flatNumber" });
    }
}
