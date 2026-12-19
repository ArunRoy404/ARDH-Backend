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
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 465;
    public bool SmtpUseSsl { get; set; } = true;
    public string SmtpUsername { get; set; } = string.Empty;
    public string SmtpPasswordEncrypted { get; set; } = string.Empty;
    public string SmtpFrom { get; set; } = string.Empty;
    public string SmtpDisplayName { get; set; } = "Ardh Property Management";
    /// <summary>Daily email reminder send time (business time, IST). Null = ReminderDefaults.SendTime.</summary>
    public TimeSpan? ReminderSendTime { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
