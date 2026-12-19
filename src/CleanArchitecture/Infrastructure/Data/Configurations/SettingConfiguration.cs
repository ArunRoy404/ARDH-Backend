using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CleanArchitecture.Domain.Constants;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Infrastructure.Data.Configurations;

public class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> builder)
    {
        builder.ToTable("settings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CompanyName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.CompanyEmail)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.Phone)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.Address)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.Icon)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.Fav)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.AdminPassword)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.BulkZipMaxSizeMb)
            .HasDefaultValue(BulkAttachmentLimits.DefaultZipSizeMb);

        builder.Property(x => x.BulkZipMaxFileSizeMb)
            .HasDefaultValue(BulkAttachmentLimits.DefaultFileSizeMb);

        builder.Property(x => x.BulkZipMaxFiles)
            .HasDefaultValue(BulkAttachmentLimits.DefaultFiles);

        builder.Property(x => x.UpdatedBy);
        builder.Property(x => x.SmtpHost).IsRequired().HasMaxLength(255).HasDefaultValue("");
        builder.Property(x => x.SmtpPort).IsRequired().HasDefaultValue(465);
        builder.Property(x => x.SmtpUseSsl).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.SmtpUsername).IsRequired().HasMaxLength(255).HasDefaultValue("");
        builder.Property(x => x.SmtpPasswordEncrypted).IsRequired().HasMaxLength(1000).HasDefaultValue("");
        builder.Property(x => x.SmtpFrom).IsRequired().HasMaxLength(255).HasDefaultValue("");
        builder.Property(x => x.SmtpDisplayName).IsRequired().HasMaxLength(255).HasDefaultValue("Ardh Property Management");
        builder.Property(x => x.ReminderSendTime).HasColumnType("time(0)");

        builder.Property(x => x.UpdatedAt)
            .IsRequired();
    }
}
