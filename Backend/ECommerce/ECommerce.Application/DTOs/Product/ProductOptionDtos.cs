namespace ECommerce.Application.DTOs.Product;

// ===== إدخال: حفظ الخيارات والتركيبات =====
public class SaveProductOptionsDto
{
    public List<OptionInputDto> Options { get; set; } = new();
    public List<VariantInputDto> Variants { get; set; } = new();
}

public class OptionInputDto
{
    public int? Id { get; set; }                       // null = خيار جديد
    public string Name { get; set; } = string.Empty;   // "اللون"
    public List<OptionValueInputDto> Values { get; set; } = new();
}

public class OptionValueInputDto
{
    public int? Id { get; set; }                       // null = قيمة جديدة
    public string Value { get; set; } = string.Empty;  // "أحمر"
    public int? ImageId { get; set; }                  // صورة من معرض المنتج (اختياري)
}

public class VariantInputDto
{
    public string Value1 { get; set; } = string.Empty;  // نص قيمة الخيار الأول
    public string? Value2 { get; set; }                 // نص قيمة الخيار الثاني (لو في خيارين)
    public int StockQuantity { get; set; }
}

// ===== إخراج =====
public class ProductOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<ProductOptionValueDto> Values { get; set; } = new();
}

public class ProductOptionValueDto
{
    public int Id { get; set; }
    public string Value { get; set; } = string.Empty;
    public int? ImageId { get; set; }                  // الفرونت بيجيب الرابط من Images بنفس الـ Id
}

public class ProductVariantDto
{
    public int Id { get; set; }
    public int Option1ValueId { get; set; }
    public int? Option2ValueId { get; set; }
    public int StockQuantity { get; set; }
}

public class VariantStockResultDto
{
    public int VariantStockQuantity { get; set; }
    public int ProductStockQuantity { get; set; }
}