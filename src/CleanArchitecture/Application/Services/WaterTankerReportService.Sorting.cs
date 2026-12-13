using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class WaterTankerReportService
{
    private async Task<IEnumerable<ExpenseRecord>> SortRows(IEnumerable<ExpenseRecord> source, string? sortBy, string? sortDir)
    {
        var names = new Dictionary<Guid, string?>();
        var keys = new Dictionary<string, Func<ExpenseRecord, object?>>
        {
            ["expenseDate"] = x => x.ExpenseDate,
            ["buildingName"] = x => x.BuildingId.HasValue ? names.GetValueOrDefault(x.BuildingId.Value) : null,
            ["flatNumber"] = x => x.ApartmentId.HasValue ? names.GetValueOrDefault(x.ApartmentId.Value) : null,
            ["tankerNumber"] = x => x.TankerNumber,
            ["timeOfDelivery"] = x => x.TimeOfDelivery,
            ["deliveryDriverName"] = x => x.DeliveryDriverName,
            ["managerInAttendance"] = x => x.ManagerInAttendance,
            ["litersFilled"] = x => x.LitersFilled,
            ["amount"] = x => x.Amount,
            ["vendorName"] = x => x.VendorId.HasValue ? names.GetValueOrDefault(x.VendorId.Value) : null,
            ["status"] = x => x.Status.ToString(),
            ["reference"] = x => x.Reference
        };
        ListSorting.Validate(sortBy, sortDir, keys.Keys);
        // GetFilteredRecords already applied the legacy date/time/tanker ordering.
        if (sortBy == null) return source;
        var rows = source.ToList();
        if (ListSorting.IsKey(sortBy, "buildingName"))
        {
            var ids = rows.Where(x => x.BuildingId.HasValue).Select(x => x.BuildingId!.Value).Distinct().ToList();
            var related = await unitOfWork.BuildingRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)x.BuildingName);
        }
        if (ListSorting.IsKey(sortBy, "flatNumber"))
        {
            var ids = rows.Where(x => x.ApartmentId.HasValue).Select(x => x.ApartmentId!.Value).Distinct().ToList();
            var related = await unitOfWork.ApartmentRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)x.FlatNumber);
        }
        if (ListSorting.IsKey(sortBy, "vendorName"))
        {
            var ids = rows.Where(x => x.VendorId.HasValue).Select(x => x.VendorId!.Value).Distinct().ToList();
            var related = await unitOfWork.VendorRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)x.Name);
        }
        return ListSorting.Apply(rows, sortBy, sortDir, keys, rows => rows, x => x.Id,
            new[] { "flatNumber", "tankerNumber" },
            (x => x.ExpenseDate, false), (x => x.TimeOfDelivery, false), (x => x.TankerNumber, false));
    }
}
