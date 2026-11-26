using System.Diagnostics.CodeAnalysis;

namespace CleanArchitecture.Shared.Models.BulkDelete;

public class BulkDeleteRequest
{
    private List<Guid> _ids = new();

    [AllowNull]
    public List<Guid> Ids
    {
        get => _ids;
        set => _ids = value ?? new List<Guid>();
    }

    public string? Password { get; set; }
}
