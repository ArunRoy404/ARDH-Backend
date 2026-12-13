using System;

namespace CleanArchitecture.Shared.Models.Occupancy;

public class VarianceReportItemViewModel
{
    public Guid ApartmentId { get; set; }
    public Guid BuildingId { get; set; }
    public string BuildingName { get; set; } = null!;
    public string FlatNumber { get; set; } = null!;
    public DateTime Month { get; set; }
    public string MonthLabel { get; set; } = null!;
    public int OccupiedDays { get; set; }
    public decimal ExpectedRent { get; set; }
    public decimal ReceivedRent { get; set; }
    public decimal Variance { get; set; }
}
