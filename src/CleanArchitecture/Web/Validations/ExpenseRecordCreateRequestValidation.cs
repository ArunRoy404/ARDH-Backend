using CleanArchitecture.Application.Common.ReferenceData;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models.Expenses;
using FluentValidation;

namespace CleanArchitecture.Web.Validations;

public class ExpenseRecordCreateRequestValidation : AbstractValidator<ExpenseRecordCreateRequest>
{
    public ExpenseRecordCreateRequestValidation()
    {
        RuleFor(x => x.ExpenseHead)
            .Must(value => ReferenceLists.TryMatch(ReferenceLists.ExpenseHeadNames, value, out _))
            .WithMessage(x => ReferenceLists.InvalidValue(x.ExpenseHead, "Expense Head", ReferenceLists.ExpenseHeadNames));

        RuleFor(x => x.PaymentMethod)
            .Must(value => ReferenceLists.TryMatch(ReferenceLists.ExpensePaymentMethods, value, out _))
            .WithMessage(x => ReferenceLists.InvalidValue(x.PaymentMethod, "Payment Method", ReferenceLists.ExpensePaymentMethods));

        RuleFor(x => x.SpecificItem)
            .Must((request, item) => ReferenceLists.FindExpenseHead(request.ExpenseHead) is not { } head ||
                ReferenceLists.TryMatch(head.Items, item, out _))
            .WithMessage(x => ReferenceLists.InvalidValue(x.SpecificItem, $"Specific Item for '{ReferenceLists.FindExpenseHead(x.ExpenseHead)?.Head}'",
                ReferenceLists.FindExpenseHead(x.ExpenseHead)?.Items ?? Array.Empty<string>()));

        RuleFor(x => x.Category)
            .Must((request, category) => ReferenceLists.FindExpenseHead(request.ExpenseHead)?.Category is not { } expected || category == expected)
            .WithMessage(x => $"Category must be '{ReferenceLists.FindExpenseHead(x.ExpenseHead)?.Category}' for Expense Head '{ReferenceLists.FindExpenseHead(x.ExpenseHead)?.Head}'.");

        RuleFor(x => x.Category)
            .IsInEnum().WithMessage("A valid expense category is required. Valid values: Utility, Operational, Maintenance, Tax, Capital.");

        RuleFor(x => x.ExpenseHead)
            .NotNull().WithMessage("Expense head is required.")
            .NotEmpty().WithMessage("Expense head is required.");

        RuleFor(x => x.SpecificItem)
            .NotNull().WithMessage("Specific item is required.")
            .NotEmpty().WithMessage("Specific item is required.");

        RuleFor(x => x.Nature)
            .NotNull().WithMessage("Expense nature is required. Valid values: Service, Material, Others.")
            .IsInEnum().WithMessage("Expense nature is required. Valid values: Service, Material, Others.");

        RuleFor(x => x.Amount)
            .NotNull().WithMessage("Amount is required.")
            .GreaterThan(0).WithMessage("Amount must be greater than 0.");

        RuleFor(x => x.Entity)
            .NotNull().WithMessage("Expense entity is required. Valid values: General, ApartmentSpecific, BuildingLevel.")
            .IsInEnum().WithMessage("Expense entity is required. Valid values: General, ApartmentSpecific, BuildingLevel.");

        RuleFor(x => x.BuildingId)
            .NotNull().WithMessage("Please select a building.");

        RuleFor(x => x.ApartmentId)
            .NotEmpty().When(x => x.Entity == ExpenseEntity.ApartmentSpecific)
            .WithMessage("Apartment is required for Apartment Specific entity.");

        RuleFor(x => x.ExpenseDate)
            .NotNull().WithMessage("Expense date is required.")
            .Must(x => !x.HasValue || x.Value.Date <= DateTime.UtcNow.AddHours(3).Date)
            .WithMessage("Expense date cannot be in the future. Please use today's date or an earlier date.");

        RuleFor(x => x.PaymentMethod)
            .NotNull().WithMessage("Payment method is required. For example: Cash, BankTransfer, Cheque, UPI, Card.")
            .NotEmpty().WithMessage("Payment method is required. For example: Cash, BankTransfer, Cheque, UPI, Card.");

        RuleFor(x => x.Status)
            .NotNull().WithMessage("Status is required. Valid values: Draft, PendingPayment, Paid.")
            .IsInEnum().WithMessage("Status is required. Valid values: Draft, PendingPayment, Paid.");

        // Water tank delivery fields - all or nothing, required for water tank deliveries
        RuleFor(x => x.TankerNumber)
            .NotEmpty().When(x => RequiresTankerFields(x))
            .WithMessage("Tanker number is required for water tank deliveries.");

        RuleFor(x => x.TimeOfDelivery)
            .NotEmpty().When(x => RequiresTankerFields(x))
            .WithMessage("Delivery time is required for water tank deliveries.")
            .Must(v => string.IsNullOrWhiteSpace(v) || TimeOfDeliveryHelper.TryParse(v, null, out _))
            .WithMessage("Time of delivery must be a valid time (e.g. '13:31', '01:31 PM') or a full date-time.");

        RuleFor(x => x.DeliveryDriverName)
            .NotEmpty().When(x => RequiresTankerFields(x))
            .WithMessage("Delivery driver name is required for water tank deliveries.");

        RuleFor(x => x.ManagerInAttendance)
            .NotEmpty().When(x => RequiresTankerFields(x))
            .WithMessage("Manager in attendance is required for water tank deliveries.");

        RuleFor(x => x.LitersFilled)
            .NotNull().When(x => RequiresTankerFields(x))
            .WithMessage("Liters filled is required for water tank deliveries.")
            .GreaterThan(0).When(x => RequiresTankerFields(x))
            .WithMessage("Liters filled must be greater than 0.");
    }

    private static bool RequiresTankerFields(ExpenseRecordCreateRequest x)
    {
        if (IsWaterTankerItem(x.SpecificItem)) return true;
        return !string.IsNullOrWhiteSpace(x.TankerNumber)
            || !string.IsNullOrWhiteSpace(x.TimeOfDelivery)
            || !string.IsNullOrWhiteSpace(x.DeliveryDriverName)
            || !string.IsNullOrWhiteSpace(x.ManagerInAttendance)
            || x.LitersFilled.HasValue;
    }

    private static bool IsWaterTankerItem(string? specificItem)
    {
        if (string.IsNullOrWhiteSpace(specificItem)) return false;
        return ReferenceLists.TryMatch(new[] { "Water Tanker" }, specificItem, out _);
    }
}
