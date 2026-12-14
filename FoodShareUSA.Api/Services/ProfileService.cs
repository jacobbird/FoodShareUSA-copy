using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Services;

public sealed class ProfileService(
    UserManager<ApplicationUser> userManager,
    AppDbContext dbContext) : IProfileService
{
    public async Task<ProfileResponse?> GetAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        return ToProfile(user, roles.ToArray());
    }

    public async Task<ProfileResponse?> UpdateAsync(string userId, UpdateProfileRequest request)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        user.DisplayName = request.DisplayName?.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();
        user.Address = request.Address?.Trim();
        user.Vehicle = request.Vehicle?.Trim();

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        return ToProfile(user, roles.ToArray());
    }

    public async Task<bool> UploadAvatarAsync(string userId, byte[] avatarBytes, string contentType)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(entity => entity.Id == userId);
        if (user is null)
        {
            return false;
        }

        user.AvatarBytes = avatarBytes;
        user.AvatarContentType = contentType;
        user.AvatarUpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<(byte[] Bytes, string ContentType)?> GetAvatarAsync(string userId)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(entity => entity.Id == userId);

        if (user?.AvatarBytes is null || user.AvatarContentType is null)
        {
            return null;
        }

        return (user.AvatarBytes, user.AvatarContentType);
    }

    private static ProfileResponse ToProfile(ApplicationUser user, string[] roles)
    {
        return new ProfileResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.PhoneNumber,
            user.Address,
            user.Vehicle,
            user.AvatarBytes is not null,
            user.AvatarUpdatedAt,
            roles);
    }
}
