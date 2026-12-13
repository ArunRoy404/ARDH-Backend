using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.Occupancy;

namespace CleanArchitecture.Application.Services;

public partial class OccupancyReportService(IUnitOfWork unitOfWork) : IOccupancyReportService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<PaginatedList<OccupancyReportItemViewModel>> GetOccupancyReport(
        Guid? buildingId,
        Guid? apartmentId,
        DateTime fromDate,
        DateTime toDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null)
    {
        var allItems = await BuildReportItems(buildingId, apartmentId, fromDate, toDate);

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var pageItems = SortOccupancy(allItems, sortBy, sortDir)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PaginatedList<OccupancyReportItemViewModel>(pageItems, allItems.Count, page, pageSize);
    }

    public async Task<OccupancyReportSummaryViewModel> GetOccupancyReportSummary(
        Guid? buildingId,
        Guid? apartmentId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken)
    {
        var items = await BuildReportItems(buildingId, apartmentId, fromDate, toDate);

        return new OccupancyReportSummaryViewModel
        {
            ApartmentCount = items.Count,
            TotalReportDays = OccupancyCalculationHelper.InclusiveDayCount(fromDate.Date, OccupancyCalculationHelper.ClampToToday(toDate)),
            TotalOccupiedDays = items.Sum(x => x.OccupiedDays),
            TotalVacantDays = items.Sum(x => x.VacantDays),
            TotalExpectedOccupiedRent = items.Sum(x => x.ExpectedOccupiedRent),
            TotalVacancyRentValue = items.Sum(x => x.VacancyRentValue),
            TotalPotentialRent = items.Sum(x => x.TotalPotentialRent),
            TotalReceivedRent = items.Sum(x => x.ReceivedRent),
            TotalVariance = items.Sum(x => x.Variance)
        };
    }

    public async Task<byte[]> ExportOccupancyReportToXlsx(
        Guid? buildingId,
        Guid? apartmentId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null)
    {
        var items = await BuildReportItems(buildingId, apartmentId, fromDate, toDate);

        var rows = new List<List<string>>
        {
            new() { "BuildingName", "FlatNumber", "TotalReportDays", "OccupiedDays", "VacantDays", "OccupiedDuration", "VacantDuration", "TotalPotentialRent", "VacancyRentValue", "ExpectedOccupiedRent", "ReceivedInBank", "Variance" }
        };

        foreach (var item in SortOccupancy(items, sortBy, sortDir))
        {
            rows.Add(new List<string>
            {
                item.BuildingName,
                item.FlatNumber,
                item.TotalReportDays.ToString(),
                item.OccupiedDays.ToString(),
                item.VacantDays.ToString(),
                item.OccupiedDurationDisplay,
                item.VacantDurationDisplay,
                item.TotalPotentialRent.ToString("F2"),
                item.VacancyRentValue.ToString("F2"),
                item.ExpectedOccupiedRent.ToString("F2"),
                item.ReceivedRent.ToString("F2"),
                item.Variance.ToString("F2")
            });
        }

        return XlsxHelper.BuildXlsx(rows, "Occupancy");
    }

    public async Task<PaginatedList<VarianceReportItemViewModel>> GetVarianceReport(
        Guid? buildingId, Guid? apartmentId, DateTime fromDate, DateTime toDate,
        int page, int pageSize, CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null)
    {
        var items = await BuildVarianceItems(buildingId, apartmentId, fromDate, toDate);
        items = SortVariance(items, sortBy, sortDir).ToList();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        return new PaginatedList<VarianceReportItemViewModel>(
            items.Skip((page - 1) * pageSize).Take(pageSize).ToList(), items.Count, page, pageSize);
    }

    public async Task<VarianceReportSummaryViewModel> GetVarianceReportSummary(
        Guid? buildingId, Guid? apartmentId, DateTime fromDate, DateTime toDate,
        CancellationToken cancellationToken)
    {
        var items = await BuildVarianceItems(buildingId, apartmentId, fromDate, toDate);
        return new VarianceReportSummaryViewModel
        {
            FlatCount = items.Select(x => x.ApartmentId).Distinct().Count(),
            MonthCount = items.Select(x => x.Month).Distinct().Count(),
            TotalExpectedRent = items.Sum(x => x.ExpectedRent),
            TotalReceivedRent = items.Sum(x => x.ReceivedRent),
            TotalVariance = items.Sum(x => x.Variance)
        };
    }

    public async Task<byte[]> ExportVarianceReportToXlsx(
        Guid? buildingId, Guid? apartmentId, DateTime fromDate, DateTime toDate,
        CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null)
    {
        var items = await BuildVarianceItems(buildingId, apartmentId, fromDate, toDate);
        items = SortVariance(items, sortBy, sortDir).ToList();
        var rows = new List<List<string>>
        {
            new() { "Month", "BuildingName", "FlatNumber", "OccupiedDays", "ExpectedRent", "ReceivedRent", "Variance" }
        };
        foreach (var item in items)
        {
            rows.Add(new List<string>
            {
                item.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                item.BuildingName,
                item.FlatNumber,
                item.OccupiedDays.ToString(),
                item.ExpectedRent.ToString("F2"),
                item.ReceivedRent.ToString("F2"),
                item.Variance.ToString("F2")
            });
        }
        if (items.Count > 0)
        {
            rows.Add(new List<string>
            {
                "TOTAL", "", "", "",
                items.Sum(x => x.ExpectedRent).ToString("F2"),
                items.Sum(x => x.ReceivedRent).ToString("F2"),
                items.Sum(x => x.Variance).ToString("F2")
            });
        }
        return XlsxHelper.BuildXlsx(rows, "Variance");
    }

    private async Task<List<VarianceReportItemViewModel>> BuildVarianceItems(
        Guid? buildingId, Guid? apartmentId, DateTime fromDate, DateTime toDate)
    {
        var timelines = await BuildFlatTimelines(buildingId, apartmentId, fromDate, toDate);
        var items = new List<VarianceReportItemViewModel>();
        foreach (var timeline in timelines)
        {
            foreach (var chunk in OccupancyCalculationHelper.SplitByCalendarMonth(timeline.Start, timeline.End))
            {
                var occupied = timeline.Occupied
                    .Select(x => OccupancyCalculationHelper.ClipToRange(x.Start, x.End, chunk.ChunkStart, chunk.ChunkEnd))
                    .Where(x => x.HasValue).Select(x => x!.Value).ToList();
                var expected = Math.Round(occupied.Sum(x => ComputeFlatRent(
                    timeline.Apartment, timeline.RentRanges, x.Start, x.End)), 2, MidpointRounding.AwayFromZero);
                var received = Math.Round(timeline.Payments
                    .Where(x => x.PaymentDate.Date >= chunk.ChunkStart && x.PaymentDate.Date <= chunk.ChunkEnd)
                    .Sum(x => x.Amount), 2, MidpointRounding.AwayFromZero);
                var month = new DateTime(chunk.ChunkStart.Year, chunk.ChunkStart.Month, 1);
                items.Add(new VarianceReportItemViewModel
                {
                    ApartmentId = timeline.Apartment.Id,
                    BuildingId = timeline.Apartment.BuildingId,
                    BuildingName = timeline.BuildingName,
                    FlatNumber = timeline.Apartment.FlatNumber,
                    Month = month,
                    MonthLabel = month.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                    OccupiedDays = occupied.Sum(x => OccupancyCalculationHelper.InclusiveDayCount(x.Start, x.End)),
                    ExpectedRent = expected,
                    ReceivedRent = received,
                    Variance = expected - received
                });
            }
        }
        return items.OrderBy(x => x.BuildingName).ThenBy(x => x.FlatNumber).ThenBy(x => x.Month).ToList();
    }

    private async Task<List<OccupancyReportItemViewModel>> BuildReportItems(Guid? buildingId, Guid? apartmentId, DateTime fromDate, DateTime toDate)
    {
        var timelines = await BuildFlatTimelines(buildingId, apartmentId, fromDate, toDate);
        var results = new List<OccupancyReportItemViewModel>();
        foreach (var timeline in timelines)
        {
            var apartment = timeline.Apartment;
            var aptStart = timeline.Start;
            var totalReportDays = OccupancyCalculationHelper.InclusiveDayCount(aptStart, timeline.End);
            var trimmedOccupied = timeline.Occupied;
            var gaps = timeline.Gaps;
            var flatRentRanges = timeline.RentRanges;
            var vacantDays = gaps.Sum(g => OccupancyCalculationHelper.InclusiveDayCount(g.Start, g.End));
            var occupiedDays = totalReportDays - vacantDays;

            var expectedOccupiedRent = trimmedOccupied.Sum(x => ComputeFlatRent(apartment, flatRentRanges, x.Start, x.End));
            var vacancyRentValue = gaps.Sum(g => ComputeFlatRent(apartment, flatRentRanges, g.Start, g.End));

            var roundedExpectedOccupiedRent = Math.Round(expectedOccupiedRent, 2, MidpointRounding.AwayFromZero);
            var roundedVacancyRentValue = Math.Round(vacancyRentValue, 2, MidpointRounding.AwayFromZero);

            var (occupiedMonths, occupiedRemDays) = OccupancyCalculationHelper.GetCalendarDurationFromDayCount(aptStart, occupiedDays);
            var (vacantMonths, vacantRemDays) = OccupancyCalculationHelper.GetCalendarDurationFromDayCount(aptStart, vacantDays);
            var receivedRent = timeline.Payments.Sum(x => x.Amount);
            var roundedReceivedRent = Math.Round(receivedRent, 2, MidpointRounding.AwayFromZero);

            results.Add(new OccupancyReportItemViewModel
            {
                ApartmentId = apartment.Id,
                FlatNumber = apartment.FlatNumber,
                BuildingId = apartment.BuildingId,
                BuildingName = timeline.BuildingName,
                TotalReportDays = totalReportDays,
                OccupiedDays = occupiedDays,
                VacantDays = vacantDays,
                OccupiedDurationDisplay = FormatDuration(occupiedMonths, occupiedRemDays),
                VacantDurationDisplay = FormatDuration(vacantMonths, vacantRemDays),
                ExpectedOccupiedRent = roundedExpectedOccupiedRent,
                VacancyRentValue = roundedVacancyRentValue,
                TotalPotentialRent = roundedExpectedOccupiedRent + roundedVacancyRentValue,
                ReceivedRent = roundedReceivedRent,
                Variance = roundedExpectedOccupiedRent - roundedReceivedRent
            });
        }

        return results;
    }

    private async Task<List<FlatTimeline>> BuildFlatTimelines(Guid? buildingId, Guid? apartmentId, DateTime fromDate, DateTime toDate)
    {
        if (fromDate == default || toDate == default)
        {
            throw ReportException.BadRequestException("fromDate and toDate are required.");
        }

        if (fromDate.Date > toDate.Date)
        {
            throw ReportException.BadRequestException("The report's from-date cannot be after its to-date.");
        }

        var rangeStart = fromDate.Date;
        var clampedTo = OccupancyCalculationHelper.ClampToToday(toDate);

        if (rangeStart > clampedTo)
        {
            throw ReportException.BadRequestException("The report's from-date cannot be after today - occupancy cannot be calculated for the future.");
        }

        var hasBuildingFilter = buildingId.HasValue && buildingId.Value != Guid.Empty;
        var hasApartmentFilter = apartmentId.HasValue && apartmentId.Value != Guid.Empty;

        var apartments = await _unitOfWork.ApartmentRepository.GetAllAsync(x =>
            (!hasBuildingFilter || x.BuildingId == buildingId!.Value) &&
            (!hasApartmentFilter || x.Id == apartmentId!.Value));

        if (apartments.Count == 0)
        {
            return new List<FlatTimeline>();
        }

        var apartmentIds = apartments.Select(a => a.Id).ToList();
        var incomeRecords = await _unitOfWork.IncomeRecordRepository.GetAllAsync(x =>
            !x.IsDeleted &&
            x.ApartmentId != null && apartmentIds.Contains(x.ApartmentId.Value) &&
            (x.Status == IncomeStatus.Paid || x.Status == IncomeStatus.Partial) &&
            x.PaymentDate.Date >= rangeStart && x.PaymentDate.Date <= clampedTo &&
            x.IncomeType == IncomeType.Rent);
        var incomeByApartment = incomeRecords
            .GroupBy(x => x.ApartmentId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var buildingIds = apartments.Select(a => a.BuildingId).Distinct().ToList();

        var buildings = await _unitOfWork.BuildingRepository.GetAllAsync(x => buildingIds.Contains(x.Id));
        var buildingMap = buildings.ToDictionary(b => b.Id, b => b.BuildingName);

        // Leases determine occupied and vacant days; rent comes from the flat timeline below.
        var allLeases = await _unitOfWork.TenantRepository.GetAllAsync(x => apartmentIds.Contains(x.ApartmentId));
        var leasesByApartment = allLeases
            .GroupBy(t => t.ApartmentId)
            .ToDictionary(g => g.Key, g => g.OrderBy(t => t.LeaseStartDate).ToList());

        var rentRanges = await _unitOfWork.ApartmentChargeHistoryRepository.GetAllAsync(x =>
            apartmentIds.Contains(x.ApartmentId) && x.ChargeType == ApartmentChargeType.Rent);
        var rentRangesByApartment = rentRanges
            .GroupBy(h => h.ApartmentId)
            .ToDictionary(g => g.Key, g => g.OrderBy(h => h.EffectiveFrom).ToList());

        var results = new List<FlatTimeline>();

        foreach (var apartment in apartments)
        {
            var aptStart = apartment.LeaseStartDate.HasValue && apartment.LeaseStartDate.Value.Date > rangeStart
                ? apartment.LeaseStartDate.Value.Date : rangeStart;
            if (aptStart > clampedTo) continue;

            var leases = leasesByApartment.TryGetValue(apartment.Id, out var l) ? l : new List<Tenant>();

            var occupiedIntervals = new List<(DateTime Start, DateTime End, Tenant Lease)>();
            foreach (var lease in leases)
            {
                var clip = OccupancyCalculationHelper.ClipToRange(lease.LeaseStartDate, lease.LeaseEndDate, aptStart, clampedTo);
                if (clip.HasValue)
                {
                    occupiedIntervals.Add((clip.Value.Start, clip.Value.End, lease));
                }
            }

            var (trimmedOccupied, gaps) = BuildTimeline(occupiedIntervals, aptStart, clampedTo);
            var flatRentRanges = rentRangesByApartment.TryGetValue(apartment.Id, out var ranges)
                ? ranges : new List<ApartmentChargeHistory>();
            var payments = incomeByApartment.TryGetValue(apartment.Id, out var income)
                ? income.Where(x => x.PaymentDate.Date >= aptStart).ToList() : new List<IncomeRecord>();
            results.Add(new FlatTimeline(apartment,
                buildingMap.TryGetValue(apartment.BuildingId, out var name) ? name : "Unknown Building",
                aptStart, clampedTo, trimmedOccupied, gaps, flatRentRanges, payments));
        }

        return results;
    }

    private sealed record FlatTimeline(
        Apartment Apartment,
        string BuildingName,
        DateTime Start,
        DateTime End,
        List<(DateTime Start, DateTime End, Tenant Lease)> Occupied,
        List<(DateTime Start, DateTime End)> Gaps,
        List<ApartmentChargeHistory> RentRanges,
        List<IncomeRecord> Payments);

    /// <summary>
    /// Walks the range left-to-right against the occupied intervals once, producing both the
    /// leftover gaps AND the occupied intervals trimmed so they never overlap each other. Doing
    /// both in the same pass guarantees OccupiedDays/VacantDays and the rent figures computed from
    /// these same trimmed intervals always agree - even if two leases' own dates happen to overlap
    /// (pre-existing legacy data, or a lease whose end date was never correctly closed out), the
    /// earlier-starting lease claims the days first and the later one only counts what's left.
    /// </summary>
    private static (List<(DateTime Start, DateTime End, Tenant Lease)> Occupied, List<(DateTime Start, DateTime End)> Gaps) BuildTimeline(
        List<(DateTime Start, DateTime End, Tenant Lease)> occupiedIntervals,
        DateTime rangeStart,
        DateTime rangeEnd)
    {
        var occupied = new List<(DateTime, DateTime, Tenant)>();
        var gaps = new List<(DateTime, DateTime)>();
        var cursor = rangeStart;

        foreach (var interval in occupiedIntervals.OrderBy(x => x.Start))
        {
            if (interval.Start > cursor)
            {
                var gapEnd = interval.Start.AddDays(-1);
                if (gapEnd >= cursor)
                {
                    gaps.Add((cursor, gapEnd));
                }
            }

            var effectiveStart = interval.Start > cursor ? interval.Start : cursor;
            if (effectiveStart <= interval.End)
            {
                occupied.Add((effectiveStart, interval.End, interval.Lease));
            }

            if (interval.End >= cursor)
            {
                cursor = interval.End.AddDays(1);
            }
        }

        if (cursor <= rangeEnd)
        {
            gaps.Add((cursor, rangeEnd));
        }

        return (occupied, gaps);
    }

    /// <summary>
    /// Prorates the flat's dated Rent ranges over an inclusive occupied or vacant interval.
    /// Uncovered days use the flat's current ExpectedRent, including gaps between ranges.
    /// Ranges are ordered by EffectiveFrom and non-overlapping under the K1 rules.
    /// </summary>
    private static decimal ComputeFlatRent(
        Apartment apartment,
        List<ApartmentChargeHistory> rentRanges,
        DateTime intervalStart,
        DateTime intervalEnd)
    {
        decimal total = 0m;
        var cursor = intervalStart;

        foreach (var range in rentRanges)
        {
            var rangeStart = range.EffectiveFrom.Date;
            if (rangeStart > intervalEnd) break;

            var rangeEnd = (range.EffectiveTo ?? intervalEnd).Date;
            var clipStart = rangeStart > cursor ? rangeStart : cursor;
            var clipEnd = rangeEnd < intervalEnd ? rangeEnd : intervalEnd;
            if (clipStart > clipEnd) continue;

            if (clipStart > cursor)
            {
                total += OccupancyCalculationHelper.ProrateRent(apartment.ExpectedRent, cursor, clipStart.AddDays(-1));
            }

            total += OccupancyCalculationHelper.ProrateRent(range.Amount, clipStart, clipEnd);
            if (clipEnd == intervalEnd) return total;
            cursor = clipEnd.AddDays(1);
        }

        if (cursor <= intervalEnd)
        {
            total += OccupancyCalculationHelper.ProrateRent(apartment.ExpectedRent, cursor, intervalEnd);
        }

        return total;
    }

    private static string FormatDuration(int months, int days)
    {
        var monthLabel = months == 1 ? "month" : "months";
        var dayLabel = days == 1 ? "day" : "days";
        return $"{months} {monthLabel}, {days} {dayLabel}";
    }
}
