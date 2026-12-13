using System.Globalization;
using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.ReferenceData;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.WaterTanker;

namespace CleanArchitecture.Application.Services;

public partial class WaterTankerReportService(IUnitOfWork unitOfWork) : IWaterTankerReportService
{
    private static readonly ReferenceLists.ExpenseHeadDefinition TankerHead =
        ReferenceLists.ExpenseHeads.Single(x => x.Head == "Supplemental Water Supply");
    private static readonly string TankerItem = TankerHead.Items.Single();

    public async Task<PaginatedList<WaterTankerReportItemViewModel>> GetWaterTankerReport(
        Guid? buildingId, DateTime fromDate, DateTime toDate, int page, int pageSize, CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null)
    {
        var records = await GetFilteredRecords(buildingId, fromDate, toDate);
        records = (await SortRows(records, sortBy, sortDir)).ToList();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var pageRecords = records.Skip((int)Math.Min((long)(page - 1) * pageSize, int.MaxValue)).Take(pageSize).ToList();
        var items = await BuildItems(pageRecords);
        return new PaginatedList<WaterTankerReportItemViewModel>(items, records.Count, page, pageSize);
    }

    public async Task<WaterTankerReportSummaryViewModel> GetWaterTankerReportSummary(
        Guid? buildingId, DateTime fromDate, DateTime toDate, CancellationToken cancellationToken)
    {
        var records = await GetFilteredRecords(buildingId, fromDate, toDate);
        return new WaterTankerReportSummaryViewModel
        {
            DeliveryCount = records.Count,
            TotalLiters = records.Sum(x => (long)(x.LitersFilled ?? 0)),
            TotalAmount = records.Sum(x => x.Amount)
        };
    }

    public async Task<byte[]> ExportWaterTankerReportToXlsx(
        Guid? buildingId, DateTime fromDate, DateTime toDate, CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null)
    {
        var records = await GetFilteredRecords(buildingId, fromDate, toDate);
        records = (await SortRows(records, sortBy, sortDir)).ToList();
        var items = await BuildItems(records);
        var culture = CultureInfo.InvariantCulture;
        var rows = new List<List<string>>
        {
            new() { "ExpenseDate", "BuildingName", "FlatNumber", "TankerNumber", "TimeOfDelivery",
                "DeliveryDriverName", "ManagerInAttendance", "LitersFilled", "Amount", "VendorName",
                "Status", "PaymentMethod", "Reference" }
        };
        foreach (var item in items)
        {
            rows.Add(new List<string>
            {
                item.ExpenseDate.ToString("yyyy-MM-dd", culture), item.BuildingName ?? "", item.FlatNumber ?? "",
                item.TankerNumber ?? "", item.TimeOfDelivery?.ToString("yyyy-MM-dd HH:mm", culture) ?? "",
                item.DeliveryDriverName ?? "", item.ManagerInAttendance ?? "", item.LitersFilled?.ToString(culture) ?? "",
                item.Amount.ToString("F2", culture), item.VendorName ?? "", item.Status.ToString(),
                item.PaymentMethod, item.Reference ?? ""
            });
        }
        if (items.Count > 0)
        {
            rows.Add(new List<string>
            {
                $"TOTAL ({items.Count} deliveries)", "", "", "", "", "", "",
                items.Sum(x => (long)(x.LitersFilled ?? 0)).ToString(culture),
                items.Sum(x => x.Amount).ToString("F2", culture), "", "", "", ""
            });
        }
        return XlsxHelper.BuildXlsx(rows, "Water Tankers");
    }

    private async Task<List<ExpenseRecord>> GetFilteredRecords(Guid? buildingId, DateTime fromDate, DateTime toDate)
    {
        if (fromDate == default || toDate == default)
            throw ReportException.BadRequestException("fromDate and toDate are required.");
        if (fromDate > toDate)
            throw ReportException.BadRequestException("The report's from-date cannot be after its to-date.");
        if (toDate.Date == DateTime.MaxValue.Date)
            throw ReportException.BadRequestException("The report's to-date must be before 9999-12-31.");

        var start = fromDate.Date;
        var endExclusive = toDate.Date.AddDays(1);
        var hasBuildingFilter = buildingId.HasValue && buildingId.Value != Guid.Empty;
        var head = TankerHead.Head;
        var item = TankerItem;
        var records = await unitOfWork.ExpenseRecordRepository.GetAllAsync(x =>
            !x.IsDeleted && x.ExpenseHead == head && x.SpecificItem == item &&
            x.ExpenseDate >= start && x.ExpenseDate < endExclusive &&
            (!hasBuildingFilter || x.BuildingId == buildingId!.Value));
        return records.OrderBy(x => x.ExpenseDate).ThenBy(x => x.TimeOfDelivery).ThenBy(x => x.TankerNumber).ToList();
    }

    private async Task<List<WaterTankerReportItemViewModel>> BuildItems(List<ExpenseRecord> records)
    {
        var buildingIds = records.Where(x => x.BuildingId.HasValue).Select(x => x.BuildingId!.Value).Distinct().ToList();
        var apartmentIds = records.Where(x => x.ApartmentId.HasValue).Select(x => x.ApartmentId!.Value).Distinct().ToList();
        var vendorIds = records.Where(x => x.VendorId.HasValue).Select(x => x.VendorId!.Value).Distinct().ToList();
        var buildings = await unitOfWork.BuildingRepository.GetAllAsync(x => buildingIds.Contains(x.Id));
        var apartments = await unitOfWork.ApartmentRepository.GetAllAsync(x => apartmentIds.Contains(x.Id));
        var vendors = await unitOfWork.VendorRepository.GetAllAsync(x => vendorIds.Contains(x.Id));
        var buildingMap = buildings.ToDictionary(x => x.Id, x => x.BuildingName);
        var apartmentMap = apartments.ToDictionary(x => x.Id, x => x.FlatNumber);
        var vendorMap = vendors.ToDictionary(x => x.Id, x => x.Name);
        return records.Select(x => new WaterTankerReportItemViewModel
        {
            ExpenseId = x.Id, ExpenseDate = x.ExpenseDate,
            BuildingId = x.BuildingId, BuildingName = x.BuildingId.HasValue ? buildingMap.GetValueOrDefault(x.BuildingId.Value) : null,
            ApartmentId = x.ApartmentId, FlatNumber = x.ApartmentId.HasValue ? apartmentMap.GetValueOrDefault(x.ApartmentId.Value) : null,
            TankerNumber = x.TankerNumber, TimeOfDelivery = x.TimeOfDelivery,
            DeliveryDriverName = x.DeliveryDriverName, ManagerInAttendance = x.ManagerInAttendance,
            LitersFilled = x.LitersFilled, Amount = x.Amount,
            VendorId = x.VendorId, VendorName = x.VendorId.HasValue ? vendorMap.GetValueOrDefault(x.VendorId.Value) : null,
            Status = x.Status, PaymentMethod = x.PaymentMethod, Reference = x.Reference
        }).ToList();
    }
}
