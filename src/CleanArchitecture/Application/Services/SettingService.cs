using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Constants;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Models.Setting;

namespace CleanArchitecture.Application.Services;

public class SettingService(IUnitOfWork unitOfWork, ICurrentUser currentUser, INotificationService notificationService) : ISettingService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly INotificationService _notificationService = notificationService;

    public async Task<SettingViewModel> Get(CancellationToken cancellationToken)
    {
        var setting = await _unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
        if (setting == null)
        {
            throw SettingException.NotFoundException("Application settings not found.");
        }

        var updatedByUser = setting.UpdatedBy.HasValue ? await _unitOfWork.UserRepository.FirstOrDefaultAsync(x => x.Id == setting.UpdatedBy.Value) : null;

        return new SettingViewModel
        {
            Id = setting.Id,
            CompanyName = setting.CompanyName,
            CompanyEmail = setting.CompanyEmail,
            Phone = setting.Phone,
            Address = setting.Address,
            Icon = setting.Icon,
            Fav = setting.Fav,
            BulkZipMaxSizeMb = setting.BulkZipMaxSizeMb,
            BulkZipMaxFileSizeMb = setting.BulkZipMaxFileSizeMb,
            BulkZipMaxFiles = setting.BulkZipMaxFiles,
            UpdatedBy = updatedByUser?.Name,
            UpdatedAt = setting.UpdatedAt
        };
    }

    public async Task<SettingPublicViewModel> GetPublic(CancellationToken cancellationToken)
    {
        var setting = await _unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
        if (setting == null)
        {
            throw SettingException.NotFoundException("Application settings not found.");
        }

        return new SettingPublicViewModel
        {
            Icon = setting.Icon,
            Fav = setting.Fav
        };
    }

    public async Task Update(SettingUpdateRequest request, CancellationToken cancellationToken)
    {
        var setting = await _unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
        if (setting == null)
        {
            throw SettingException.NotFoundException("Application settings not found.");
        }

        // Verify admin password before allowing update to general settings
        bool isValidPassword = false;
        try
        {
            isValidPassword = StringHelper.Verify(request.AdminPassword, setting.AdminPassword);
        }
        catch
        {
            // Verify might throw if it's not a valid BCrypt hash
        }

        if (!isValidPassword)
        {
            throw SettingException.BadRequestException("Invalid Admin password.");
        }

        var zipSizeMb = request.BulkZipMaxSizeMb ?? setting.BulkZipMaxSizeMb;
        var fileSizeMb = request.BulkZipMaxFileSizeMb ?? setting.BulkZipMaxFileSizeMb;
        var maxFiles = request.BulkZipMaxFiles ?? setting.BulkZipMaxFiles;

        if (zipSizeMb is < BulkAttachmentLimits.MinZipSizeMb or > BulkAttachmentLimits.MaxZipSizeMb)
        {
            throw SettingException.BadRequestException(
                $"Max zip size must be between {BulkAttachmentLimits.MinZipSizeMb} and {BulkAttachmentLimits.MaxZipSizeMb} MB.");
        }

        if (fileSizeMb is < BulkAttachmentLimits.MinFileSizeMb or > BulkAttachmentLimits.MaxFileSizeMb)
        {
            throw SettingException.BadRequestException(
                $"Max size per file must be between {BulkAttachmentLimits.MinFileSizeMb} and {BulkAttachmentLimits.MaxFileSizeMb} MB.");
        }

        if (maxFiles is < BulkAttachmentLimits.MinFiles or > BulkAttachmentLimits.MaxFiles)
        {
            throw SettingException.BadRequestException(
                $"Max number of files must be between {BulkAttachmentLimits.MinFiles} and {BulkAttachmentLimits.MaxFiles}.");
        }

        if (fileSizeMb > zipSizeMb)
        {
            throw SettingException.BadRequestException("Max size per file cannot exceed the max zip size.");
        }

        setting.CompanyName = request.CompanyName;
        setting.CompanyEmail = request.CompanyEmail;
        setting.Phone = request.Phone;
        setting.Address = request.Address;
        setting.Icon = request.Icon;
        setting.Fav = request.Fav;
        setting.BulkZipMaxSizeMb = zipSizeMb;
        setting.BulkZipMaxFileSizeMb = fileSizeMb;
        setting.BulkZipMaxFiles = maxFiles;

        var userId = _currentUser.GetCurrentUserId();
        if (userId != Guid.Empty)
        {
            setting.UpdatedBy = userId;
        }
        setting.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.SettingRepository.Update(setting);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateNotificationInternal("admin", "Settings Updated", "Application settings were updated.", cancellationToken);
    }

    public async Task UpdatePassword(SettingUpdatePasswordRequest request, CancellationToken cancellationToken)
    {
        var setting = await _unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
        if (setting == null)
        {
            throw SettingException.NotFoundException("Application settings not found.");
        }

        bool isValidPassword = false;
        try
        {
            isValidPassword = StringHelper.Verify(request.CurrentPassword, setting.AdminPassword);
        }
        catch
        {
            // Verify might throw if it's not a valid BCrypt hash
        }

        if (!isValidPassword)
        {
            throw SettingException.BadRequestException("Invalid current password.");
        }

        setting.AdminPassword = request.NewPassword.Hash();

        var userId = _currentUser.GetCurrentUserId();
        if (userId != Guid.Empty)
        {
            setting.UpdatedBy = userId;
        }
        setting.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.SettingRepository.Update(setting);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateNotificationInternal("admin", "Admin Password Changed", "The admin password was changed.", cancellationToken);
    }
}
