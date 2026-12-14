using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Api.Services;

public interface IProfileService
{
    Task<ProfileResponse?> GetAsync(string userId);

    Task<ProfileResponse?> UpdateAsync(string userId, UpdateProfileRequest request);

    Task<bool> UploadAvatarAsync(string userId, byte[] avatarBytes, string contentType);

    Task<(byte[] Bytes, string ContentType)?> GetAvatarAsync(string userId);
}
