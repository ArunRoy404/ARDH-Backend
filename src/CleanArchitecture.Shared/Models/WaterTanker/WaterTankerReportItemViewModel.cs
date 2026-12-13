using System;
using CleanArchitecture.Shared.Domain.Enums;

namespace CleanArchitecture.Shared.Models.WaterTanker;

public class WaterTankerReportItemViewModel
{
    public Guid ExpenseId { get; set; }
    public DateTime ExpenseDate { get; set; }
    public Guid? BuildingId { get; set; }
    public string? BuildingName { get; set; }
    public Guid? ApartmentId { get; set; }
    public string? FlatNumber { get; set; }
    public string? TankerNumber { get; set; }
    public DateTime? TimeOfDelivery { get; set; }
    public string? DeliveryDriverName { get; set; }
    public string? ManagerInAttendance { get; set; }
    public int? LitersFilled { get; set; }
    public decimal Amount { get; set; }
    public Guid? VendorId { get; set; }
    public string? VendorName { get; set; }
    public ExpenseStatus Status { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? Reference { get; set; }
}
