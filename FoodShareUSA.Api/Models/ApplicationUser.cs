using Microsoft.AspNetCore.Identity;

namespace FoodShareUSA.Api.Models;

public sealed class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
    public string? Address { get; set; }
    public string? Vehicle { get; set; }
    public byte[]? AvatarBytes { get; set; }
    public string? AvatarContentType { get; set; }
    public DateTimeOffset? AvatarUpdatedAt { get; set; }
}
