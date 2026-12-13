using CleanArchitecture.Application.Common.ReferenceData;
using CleanArchitecture.Shared.Models.Apartment;
using FluentValidation;

namespace CleanArchitecture.Web.Validations;

public class ApartmentCreateRequestValidation : AbstractValidator<ApartmentCreateRequest>
{
    public ApartmentCreateRequestValidation()
    {
        RuleFor(x => x.ApartmentType)
            .Must(value => ReferenceLists.TryMatch(ReferenceLists.ApartmentTypes, value, out _))
            .WithMessage(x => ReferenceLists.InvalidValue(x.ApartmentType, "Apartment Type", ReferenceLists.ApartmentTypes));

        RuleFor(x => x.LeaseStartDate)
            // One day of leeway: "today" in India (UTC+5:30) is already tomorrow in UTC until 05:30.
            .Must(value => !value.HasValue || value.Value.Date <= DateTime.UtcNow.Date.AddDays(1))
            .WithMessage("ARDH lease start date cannot be in the future.");

        RuleFor(x => x.BuildingId)
            .NotEmpty().WithMessage("Building ID is required.");

        RuleFor(x => x.OwnerId)
            .NotEmpty().WithMessage("Owner ID is required.");

        RuleFor(x => x.NestawayId)
            .NotEmpty().WithMessage("Nestaway ID is required.")
            .MaximumLength(50).WithMessage("Nestaway ID cannot exceed 50 characters.");

        RuleFor(x => x.FlatNumber)
            .NotEmpty().WithMessage("Flat number is required.")
            .MaximumLength(20).WithMessage("Flat number cannot exceed 20 characters.");

        RuleFor(x => x.Floor)
            .GreaterThanOrEqualTo(0).WithMessage("Floor number cannot be negative.");

        RuleFor(x => x.ApartmentType)
            .NotEmpty().WithMessage("Apartment type is required.");

        RuleFor(x => x.AreaSqft)
            .GreaterThan(0).WithMessage("Area sqft must be greater than 0.")
            .When(x => x.AreaSqft.HasValue);

        RuleFor(x => x.Bedrooms)
            .GreaterThanOrEqualTo(0).WithMessage("Bedrooms cannot be negative.")
            .When(x => x.Bedrooms.HasValue);

        RuleFor(x => x.Bathrooms)
            .GreaterThanOrEqualTo(0).WithMessage("Bathrooms cannot be negative.")
            .When(x => x.Bathrooms.HasValue);

        RuleFor(x => x.ParkingSlot)
            .MaximumLength(50).WithMessage("Parking slot cannot exceed 50 characters.")
            .When(x => x.ParkingSlot != null);

        RuleFor(x => x.ExpectedRent)
            .GreaterThanOrEqualTo(0).WithMessage("Expected rent cannot be negative.");

        RuleFor(x => x.MaintenanceCharge)
            .GreaterThanOrEqualTo(0).WithMessage("Maintenance charge cannot be negative.");

        RuleFor(x => x.WaterCharge)
            .GreaterThanOrEqualTo(0).WithMessage("Water charge cannot be negative.");
    }
}
