using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Domain.Enums;

namespace CleanArchitecture.Application.Common.Utilities;

public static class ApartmentOccupancyHelper
{
    public static bool HoldsOrAwaitsFlat(Tenant tenant, DateTime today)
        => !tenant.IsDeleted && tenant.Status == TenantStatus.Active &&
            (tenant.LeaseEndDate == null || tenant.LeaseEndDate.Value.Date >= today);

    public static Tenant? SelectCurrentTenant(IEnumerable<Tenant> candidates, DateTime today)
    {
        var eligibleTenants = candidates.Where(tenant => HoldsOrAwaitsFlat(tenant, today)).ToList();
        var startedTenant = eligibleTenants
            .Where(tenant => tenant.LeaseStartDate.Date <= today)
            .MaxBy(tenant => tenant.LeaseStartDate);

        return startedTenant ?? eligibleTenants.MinBy(tenant => tenant.LeaseStartDate);
    }

    public static async Task<Guid?> ResolveCurrentTenantIdAsync(IUnitOfWork unitOfWork, Guid apartmentId, Guid? excludeTenantId, Tenant? includeTenant)
    {
        var today = DateTime.UtcNow.Date;
        var includeTenantId = includeTenant?.Id;
        var candidates = await unitOfWork.TenantRepository.GetAllAsync(tenant =>
            tenant.ApartmentId == apartmentId && tenant.Id != excludeTenantId && tenant.Id != includeTenantId);

        if (includeTenant != null)
        {
            candidates.Add(includeTenant);
        }

        return SelectCurrentTenant(candidates, today)?.Id;
    }
}
