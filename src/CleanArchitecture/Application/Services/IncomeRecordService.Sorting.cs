using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class IncomeRecordService
{
    private async Task<IEnumerable<IncomeRecord>> SortRows(IEnumerable<IncomeRecord> source, string? sortBy, string? sortDir)
    {
        var names = new Dictionary<Guid, string?>();
        var keys = new Dictionary<string, Func<IncomeRecord, object?>>
        {
            ["type"] = x => x.IncomeType.ToString(),
            ["amount"] = x => x.Amount,
            ["flat"] = x => x.ApartmentId.HasValue ? names.GetValueOrDefault(x.ApartmentId.Value) : null,
            ["building"] = x => x.BuildingId.HasValue ? names.GetValueOrDefault(x.BuildingId.Value) : null,
            ["date"] = x => x.PaymentDate,
            ["method"] = x => x.PaymentMethod.ToString(),
            ["status"] = x => x.Status.ToString()
        };
        ListSorting.Validate(sortBy, sortDir, keys.Keys);
        if (sortBy == null) return source.OrderByDescending(x => x.PaymentDate);
        var rows = source.ToList();
        if (ListSorting.IsKey(sortBy, "flat"))
        {
            var ids = rows.Where(x => x.ApartmentId.HasValue).Select(x => x.ApartmentId!.Value).Distinct().ToList();
            var related = await _unitOfWork.ApartmentRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)x.FlatNumber);
        }
        if (ListSorting.IsKey(sortBy, "building"))
        {
            var ids = rows.Where(x => x.BuildingId.HasValue).Select(x => x.BuildingId!.Value).Distinct().ToList();
            var related = await _unitOfWork.BuildingRepository.GetAllAsync(x => ids.Contains(x.Id));
            names = related.ToDictionary(x => x.Id, x => (string?)x.BuildingName);
        }
        return ListSorting.Apply(rows, sortBy, sortDir, keys, rows => rows.OrderByDescending(x => x.PaymentDate), x => x.Id,
            new[] { "flat" }, (x => x.PaymentDate, true));
    }
}
