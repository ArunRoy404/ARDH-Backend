using System;
using CleanArchitecture.Shared.Domain.Enums;

namespace CleanArchitecture.Shared.Models.ApartmentChargeHistory;

public class ApartmentChargeRangeCreateRequest
{
    public ApartmentChargeType ChargeType { get; set; }
    public decimal Amount { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
}
