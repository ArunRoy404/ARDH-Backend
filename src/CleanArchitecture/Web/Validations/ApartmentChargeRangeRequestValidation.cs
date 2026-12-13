using CleanArchitecture.Shared.Models.ApartmentChargeHistory;
using FluentValidation;

namespace CleanArchitecture.Web.Validations;

public class ApartmentChargeRangeCreateRequestValidation : AbstractValidator<ApartmentChargeRangeCreateRequest>
{
    public ApartmentChargeRangeCreateRequestValidation()
    {
        RuleFor(x => x.ChargeType).IsInEnum().WithMessage("ChargeType must be Rent, Maintenance or Water.");
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0).WithMessage("Amount cannot be negative.");
        RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage("EffectiveFrom is required.");
        RuleFor(x => x.EffectiveTo).Must((request, to) => !to.HasValue || to.Value.Date >= request.EffectiveFrom.Date)
            .WithMessage("EffectiveTo must be on or after EffectiveFrom.");
    }
}

public class ApartmentChargeRangeUpdateRequestValidation : AbstractValidator<ApartmentChargeRangeUpdateRequest>
{
    public ApartmentChargeRangeUpdateRequestValidation() => Include(new ApartmentChargeRangeCreateRequestValidation());
}
