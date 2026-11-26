namespace CleanArchitecture.Shared.Models.BulkDelete;

public class BulkDeleteFailure
{
    public Guid Id { get; set; }
    public string Reason { get; set; } = string.Empty;
}
