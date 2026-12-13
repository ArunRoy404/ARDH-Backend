namespace CleanArchitecture.Shared.Models.Occupancy;

public class VarianceReportSummaryViewModel
{
    public int FlatCount { get; set; }
    public int MonthCount { get; set; }
    public decimal TotalExpectedRent { get; set; }
    public decimal TotalReceivedRent { get; set; }
    public decimal TotalVariance { get; set; }
}
