using ECommerce.Domain.Entities;

namespace ECommerce.Application.Interfaces.Services;

public interface IStockService
{
    // بتتحقق من كل سطور السلة وتخصم المخزون (تركيبة + منتج) من غير ما تحفظ.
    // بترجّع نص الاختيار لكل تركيبة (VariantId -> "اللون: أحمر · المقاس: M")، أو null لو أي سطر غير صالح
    // (وفي الحالة دي مفيش أي تعديل اتعمل).
    Task<Dictionary<int, string>?> TryDeductAsync(IReadOnlyCollection<CartItem> items);

    // بترجّع المخزون لسطور طلب اتلغى، من غير ما تحفظ. محتاجة OrderItem.Product محمّل
    Task RestoreAsync(IEnumerable<OrderItem> items);
}