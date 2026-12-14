namespace FoodShareUSA.Api.Models;

public sealed class GleanerCrew
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    // One member per line.
    public string Members { get; set; } = string.Empty;

    public Guid OwnerId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

public sealed record CrewRequest(string? Name, IReadOnlyList<string>? Members);

public sealed record CrewDto(Guid Id, string Name, IReadOnlyList<string> Members, DateTimeOffset CreatedAt)
{
    public static CrewDto From(GleanerCrew crew) => new(
        crew.Id,
        crew.Name,
        crew.Members.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        crew.CreatedAt);
}
