using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Shared.Models.Occupancy;

namespace CleanArchitecture.Application.Services;

public partial class OccupancyReportService
{
    private static IEnumerable<OccupancyReportItemViewModel> SortOccupancy(IEnumerable<OccupancyReportItemViewModel> rows, string? sortBy, string? sortDir)
    {
        var keys = new Dictionary<string, Func<OccupancyReportItemViewModel, object?>>
        {
            ["building"] = x => x.BuildingName,
            ["flat"] = x => x.FlatNumber,
            ["occupiedDuration"] = x => x.OccupiedDays,
            ["vacantDuration"] = x => x.VacantDays,
            ["occupancyRate"] = x => x.TotalReportDays > 0 ? (decimal)x.OccupiedDays / x.TotalReportDays : 0m,
            ["totalPotentialRent"] = x => x.TotalPotentialRent,
            ["vacancyRentValue"] = x => x.VacancyRentValue,
            ["expectedOccupiedRent"] = x => x.ExpectedOccupiedRent,
            ["receivedRent"] = x => x.ReceivedRent,
            ["variance"] = x => x.Variance
        };
        return ListSorting.Apply(rows, sortBy, sortDir, keys,
            rows => rows.OrderBy(x => x.BuildingName).ThenBy(x => x.FlatNumber), x => x.ApartmentId,
            new[] { "flat" }, (x => x.BuildingName, false), (x => x.FlatNumber, false));
    }

    private static IEnumerable<VarianceReportItemViewModel> SortVariance(IEnumerable<VarianceReportItemViewModel> rows, string? sortBy, string? sortDir)
    {
        var keys = new Dictionary<string, Func<VarianceReportItemViewModel, object?>>
        {
            ["monthLabel"] = x => x.Month,
            ["buildingName"] = x => x.BuildingName,
            ["flatNumber"] = x => x.FlatNumber,
            ["occupiedDays"] = x => x.OccupiedDays,
            ["expectedRent"] = x => x.ExpectedRent,
            ["receivedRent"] = x => x.ReceivedRent,
            ["variance"] = x => x.Variance
        };
        return ListSorting.Apply(rows, sortBy, sortDir, keys,
            rows => rows.OrderBy(x => x.BuildingName).ThenBy(x => x.FlatNumber).ThenBy(x => x.Month), x => x.ApartmentId,
            new[] { "flatNumber" }, (x => x.BuildingName, false), (x => x.FlatNumber, false), (x => x.Month, false));
    }

}
