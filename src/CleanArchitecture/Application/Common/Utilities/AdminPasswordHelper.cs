using System.Threading.Tasks;

namespace CleanArchitecture.Application.Common.Utilities;

public static class AdminPasswordHelper
{
    public static async Task<bool> IsValidAsync(IUnitOfWork unitOfWork, string? password)
    {
        var settings = await unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
        return settings != null && !string.IsNullOrEmpty(password) &&
               StringHelper.Verify(password, settings.AdminPassword);
    }
}
