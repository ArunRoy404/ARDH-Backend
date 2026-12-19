using CleanArchitecture.Shared.Models.Setting;

namespace CleanArchitecture.Application.Common.Interfaces;

public interface IReminderSettingsService
{
    Task<ReminderSettingsViewModel> Get(CancellationToken cancellationToken);
    Task Update(ReminderSettingsUpdateRequest request, CancellationToken cancellationToken);
}
