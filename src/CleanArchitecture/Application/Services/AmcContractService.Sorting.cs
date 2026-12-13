using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Services;

public partial class AmcContractService
{
    private static IEnumerable<AmcContract> SortRows(IEnumerable<AmcContract> source, string? sortBy, string? sortDir, Dictionary<Guid, string> equipmentMap, Dictionary<Guid, (string Name, string CompanyName)> vendorMap)
    {
        var keys = new Dictionary<string, Func<AmcContract, object?>>
        {
            ["amcCode"] = x => x.AmcCode,
            ["title"] = x => x.ContractTitle,
            ["type"] = x => x.ContractType.ToString(),
            ["equipment"] = x => equipmentMap.GetValueOrDefault(x.EquipmentId, "Unknown Equipment"),
            ["vendor"] = x => vendorMap.TryGetValue(x.VendorId, out var v) ? (string.IsNullOrEmpty(v.CompanyName) ? v.Name : v.CompanyName) : "Unknown Vendor",
            ["frequency"] = x => x.ServiceFrequency.ToString(),
            ["amount"] = x => x.ContractAmount,
            ["status"] = x => x.Status.ToString()
        };
        return ListSorting.Apply(source, sortBy, sortDir, keys, rows => rows.OrderByDescending(x => x.CreatedAt), x => x.Id, null, (x => x.CreatedAt, true));
    }
}
