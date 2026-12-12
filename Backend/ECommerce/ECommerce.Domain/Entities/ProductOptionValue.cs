namespace ECommerce.Domain.Entities;

public class ProductOptionValue
{
    public int Id { get; set; }

    public int OptionId { get; set; }
    public ProductOption Option { get; set; } = null!;

    public string Value { get; set; } = string.Empty; // "أحمر" / "M"
    public int SortOrder { get; set; }

    // false = البائع شالها لكنها مرتبطة بتركيبة اتطلبت قبل كده، فبتفضل في السجل ومبتظهرش للعملاء
    public bool IsActive { get; set; } = true;

    // اختياري: صورة من معرض المنتج بتظهر لما العميل يختار القيمة دي (لل لون عادةً)
    public int? ProductImageId { get; set; }
    public ProductImage? Image { get; set; }
}