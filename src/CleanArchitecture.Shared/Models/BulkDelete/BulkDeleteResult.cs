namespace CleanArchitecture.Shared.Models.BulkDelete;

public class BulkDeleteResult
{
    public int Deleted { get; set; }
    public List<BulkDeleteFailure> Failed { get; set; } = new();
}
