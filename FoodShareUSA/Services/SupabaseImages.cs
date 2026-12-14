using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace FoodShareUSA;

public static class SupabaseImages
{
    public const string DefaultBucket = "Food Share USA";

    private static string? baseUrl;

    public static void Configure(IConfiguration configuration)
    {
        var url = configuration["Supabase:Url"];
        var bucket = configuration["Supabase:StorageBucket"];
        var folder = configuration["Supabase:StorageFolder"];
        if (string.IsNullOrWhiteSpace(bucket))
        {
            bucket = DefaultBucket;
        }

        var prefix = string.IsNullOrWhiteSpace(folder)
            ? string.Empty
            : string.Join('/', folder.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Uri.EscapeDataString)) + "/";

        baseUrl = Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            ? $"{uri.AbsoluteUri.TrimEnd('/')}/storage/v1/object/public/{Uri.EscapeDataString(bucket.Trim())}/{prefix}"
            : null;
    }

    public static ImageSource? Resolve(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        if (baseUrl is null)
        {
            return ImageSource.FromFile(fileName);
        }

        return ImageSource.FromUri(new Uri(baseUrl + Uri.EscapeDataString(fileName.Trim())));
    }
}

public sealed class BucketImageConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        SupabaseImages.Resolve(value as string);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

[ContentProperty(nameof(Name))]
public sealed class BucketImageExtension : IMarkupExtension<ImageSource?>
{
    public string? Name { get; set; }

    public ImageSource? ProvideValue(IServiceProvider serviceProvider) => SupabaseImages.Resolve(Name);

    object? IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
