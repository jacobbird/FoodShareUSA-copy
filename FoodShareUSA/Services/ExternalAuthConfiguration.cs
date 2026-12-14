using Microsoft.Extensions.Configuration;

namespace FoodShareUSA.Services;

public sealed record ExternalAuthConfiguration(string SupabaseUrl, string SupabaseAnonKey)
{
    public static ExternalAuthConfiguration From(IConfiguration configuration)
    {
        var url = configuration["Supabase:Url"];
        var anonKey = configuration["Supabase:AnonKey"];
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || string.IsNullOrWhiteSpace(anonKey))
        {
            throw new InvalidOperationException("Configure Supabase:Url and Supabase:AnonKey before using Google or Apple sign-in.");
        }

        return new ExternalAuthConfiguration(uri.AbsoluteUri.TrimEnd('/'), anonKey);
    }
}
