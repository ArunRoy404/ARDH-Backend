using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models.ApartmentChargeHistory;

namespace CleanArchitecture.Application.Services;

public partial class ApartmentService
{
    private static ApartmentChargeHistory NewRange(Guid apartmentId, ApartmentChargeType type, decimal amount, DateTime from, DateTime? to) => new()
    {
        Id = Guid.NewGuid(), ApartmentId = apartmentId, ChargeType = type, Amount = amount,
        EffectiveFrom = from.Date, EffectiveTo = to?.Date, CreatedAt = DateTime.UtcNow
    };

    private static bool CoversToday(ApartmentChargeHistory range) =>
        range.EffectiveFrom.Date <= DateTime.UtcNow.Date &&
        (!range.EffectiveTo.HasValue || range.EffectiveTo.Value.Date >= DateTime.UtcNow.Date);

    private static string DescribeRange(ApartmentChargeHistory range) =>
        $"{range.ChargeType} range {range.EffectiveFrom:dd/MM/yyyy} \u2013 {(range.EffectiveTo.HasValue ? range.EffectiveTo.Value.ToString("dd/MM/yyyy") : "open")}, amount {range.Amount}";

    // All writers validate inclusive whole-day intervals through this helper.
    private static void ValidateChargeRange(Apartment apartment, ApartmentChargeHistory candidate, IEnumerable<ApartmentChargeHistory> others)
    {
        if (!Enum.IsDefined(candidate.ChargeType))
            throw ApartmentException.BadRequestException("ChargeType must be Rent, Maintenance or Water.");
        if (candidate.Amount < 0)
            throw ApartmentException.BadRequestException("Amount cannot be negative.");
        if (candidate.EffectiveFrom == default)
            throw ApartmentException.BadRequestException("EffectiveFrom is required.");
        if (candidate.EffectiveTo?.Date < candidate.EffectiveFrom.Date)
            throw ApartmentException.BadRequestException("EffectiveTo must be on or after EffectiveFrom.");
        var conflict = others.OrderBy(x => x.EffectiveFrom).FirstOrDefault(x =>
            x.ApartmentId == candidate.ApartmentId && x.ChargeType == candidate.ChargeType &&
            x.EffectiveFrom.Date <= (candidate.EffectiveTo?.Date ?? DateTime.MaxValue.Date) &&
            candidate.EffectiveFrom.Date <= (x.EffectiveTo?.Date ?? DateTime.MaxValue.Date));
        if (conflict != null)
            throw ApartmentException.BadRequestException(
                $"{DescribeRange(candidate)} for flat {apartment.FlatNumber} overlaps an existing range {DescribeRange(conflict)}. Edit or delete that range first.");
    }

    private async Task<Apartment> ChargeApartment(Guid id) =>
        await _unitOfWork.ApartmentRepository.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted)
        ?? throw ApartmentException.NotFoundException();

    private void SyncCharge(Apartment apartment, ApartmentChargeHistory range)
    {
        if (!CoversToday(range)) return;
        switch (range.ChargeType)
        {
            case ApartmentChargeType.Rent: apartment.ExpectedRent = range.Amount; break;
            case ApartmentChargeType.Maintenance: apartment.MaintenanceCharge = range.Amount; break;
            case ApartmentChargeType.Water: apartment.WaterCharge = range.Amount; break;
        }
        apartment.UpdatedAt = DateTime.UtcNow;
        apartment.UpdatedBy = _currentUser.GetCurrentUserId();
        _unitOfWork.ApartmentRepository.Update(apartment);
    }

    public async Task AddChargeRange(Guid apartmentId, ApartmentChargeRangeCreateRequest request, CancellationToken cancellationToken)
    {
        var apartment = await ChargeApartment(apartmentId);
        var range = NewRange(apartmentId, request.ChargeType, request.Amount, request.EffectiveFrom, request.EffectiveTo);
        var history = await _unitOfWork.ApartmentChargeHistoryRepository.GetAllAsync(x => x.ApartmentId == apartmentId && x.ChargeType == request.ChargeType);
        var open = range.EffectiveTo == null
            ? history.Where(x => x.EffectiveTo == null && x.EffectiveFrom.Date < range.EffectiveFrom).OrderBy(x => x.EffectiveFrom).FirstOrDefault()
            : null;
        // Use a detached proposal: failed validation must not close the old row.
        var others = history.Where(x => x.Id != open?.Id).ToList();
        ApartmentChargeHistory? closed = null;
        if (open != null)
        {
            closed = NewRange(apartmentId, open.ChargeType, open.Amount, open.EffectiveFrom, range.EffectiveFrom.AddDays(-1));
            ValidateChargeRange(apartment, closed, others);
            others.Add(closed);
        }
        ValidateChargeRange(apartment, range, others);
        var old = open == null ? "none" : DescribeRange(open);
        if (open != null)
        {
            open.EffectiveTo = closed!.EffectiveTo;
            _unitOfWork.ApartmentChargeHistoryRepository.Update(open);
        }
        await _unitOfWork.ApartmentChargeHistoryRepository.AddAsync(range);
        SyncCharge(apartment, range);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityService.CreateActivity("Create", "Apartment", apartmentId, apartment.BuildingId,
            $"Flat {apartment.FlatNumber} charge range: old {old}; new {DescribeRange(range)}" +
            (closed == null ? "." : $"; previous range now {DescribeRange(closed)}."), cancellationToken);
    }

    public async Task UpdateChargeRange(Guid apartmentId, Guid rangeId, ApartmentChargeRangeUpdateRequest request, CancellationToken cancellationToken)
    {
        var apartment = await ChargeApartment(apartmentId);
        var range = await _unitOfWork.ApartmentChargeHistoryRepository.FirstOrDefaultAsync(x => x.Id == rangeId && x.ApartmentId == apartmentId)
            ?? throw ApartmentException.NotFoundException("The specified charge range does not exist for this apartment.");
        var candidate = NewRange(apartmentId, request.ChargeType, request.Amount, request.EffectiveFrom, request.EffectiveTo);
        var others = await _unitOfWork.ApartmentChargeHistoryRepository.GetAllAsync(x => x.ApartmentId == apartmentId && x.ChargeType == request.ChargeType && x.Id != rangeId);
        ValidateChargeRange(apartment, candidate, others);
        var old = DescribeRange(range);
        range.ChargeType = candidate.ChargeType;
        range.Amount = candidate.Amount;
        range.EffectiveFrom = candidate.EffectiveFrom;
        range.EffectiveTo = candidate.EffectiveTo;
        _unitOfWork.ApartmentChargeHistoryRepository.Update(range);
        SyncCharge(apartment, range);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityService.CreateActivity("Update", "Apartment", apartmentId, apartment.BuildingId,
            $"Flat {apartment.FlatNumber} charge range: old {old}; new {DescribeRange(range)}.", cancellationToken);
    }

    public async Task DeleteChargeRange(Guid apartmentId, Guid rangeId, CancellationToken cancellationToken)
    {
        var apartment = await ChargeApartment(apartmentId);
        var range = await _unitOfWork.ApartmentChargeHistoryRepository.FirstOrDefaultAsync(x => x.Id == rangeId && x.ApartmentId == apartmentId)
            ?? throw ApartmentException.NotFoundException("The specified charge range does not exist for this apartment.");
        _unitOfWork.ApartmentChargeHistoryRepository.Delete(range);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _activityService.CreateActivity("Delete", "Apartment", apartmentId, apartment.BuildingId,
            $"Flat {apartment.FlatNumber} charge range: old {DescribeRange(range)}; new none.", cancellationToken);
    }
}
