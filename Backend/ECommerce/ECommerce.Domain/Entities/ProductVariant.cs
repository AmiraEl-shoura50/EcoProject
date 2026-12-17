namespace ECommerce.Domain.Entities;

public class ProductVariant
{
    public int Id { get; set; } // الـ Identity بيبدأ من 1، فالقيمة 0 محجوزة لـ "من غير خيارات"

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Option1ValueId { get; set; }
    public ProductOptionValue Option1Value { get; set; } = null!;

    public int? Option2ValueId { get; set; } // null لو المنتج ليه خيار واحد بس
    public ProductOptionValue? Option2Value { get; set; }
    // Concurrency Token: بيمنع بيع نفس القطعة مرتين لو عميلين اشتروا في نفس اللحظة
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
} 