using System;
using CleanArchitecture.Domain.Constants;

namespace CleanArchitecture.Domain.Entities;

public class Setting
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string CompanyName { get; set; } = string.Empty;
    public string CompanyEmail { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Fav { get; set; } = string.Empty;
    public string AdminPassword { get; set; } = string.Empty;
    public int BulkZipMaxSizeMb { get; set; } = BulkAttachmentLimits.DefaultZipSizeMb;
    public int BulkZipMaxFileSizeMb { get; set; } = BulkAttachmentLimits.DefaultFileSizeMb;
    public int BulkZipMaxFiles { get; set; } = BulkAttachmentLimits.DefaultFiles;
    public Guid? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
