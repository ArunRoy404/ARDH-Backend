using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Models.User;

namespace CleanArchitecture.Application.Common.Mappings;

public static class UserMappings
{
    public static UserProfileResponse ToProfileResponse(this User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Phone = user.Phone,
        Role = user.Role,
        Address = user.Address ?? string.Empty,
        AvatarUrl = user.AvatarUrl ?? string.Empty,
        IsActive = user.IsActive,
        Permissions = user.Permissions ?? string.Empty,
        ReceiveEmailNotifications = user.ReceiveEmailNotifications,
        LastLoginAt = user.LastLoginAt,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };
}
