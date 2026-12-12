using ECommerce.Domain.Entities;

namespace ECommerce.Application.Common;

public static class VariantInfo
{
    // محتاج Option1Value.Option و Option2Value.Option محمّلين
    // "اللون: أحمر · المقاس: M"
    public static string OptionsText(ProductVariant variant)
    {
        var parts = new List<string> { $"{variant.Option1Value.Option.Name}: {variant.Option1Value.Value}" };

        if (variant.Option2Value is { } second)
            parts.Add($"{second.Option.Name}: {second.Value}");

        return string.Join(" · ", parts);
    }

    // محتاج Option1Value.Image و Option2Value.Image محمّلين. null لو مفيش قيمة مربوطة بصورة
    public static string? ImageUrl(ProductVariant variant)
        => variant.Option1Value.Image?.ImageUrl ?? variant.Option2Value?.Image?.ImageUrl;
}