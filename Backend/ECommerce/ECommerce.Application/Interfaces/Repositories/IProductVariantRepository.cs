using ECommerce.Domain.Entities;

namespace ECommerce.Application.Interfaces.Repositories;

public interface IProductVariantRepository : IGenericRepository<ProductVariant>
{
    Task<List<ProductVariant>> GetByIdsAsync(IReadOnlyCollection<int> ids);

    // أي من التركيبات دي اتطلبت قبل كده؟ (بتحدد: قفل ولا مسح)
    Task<HashSet<int>> GetOrderedVariantIdsAsync(IReadOnlyCollection<int> variantIds);

    // null لو التركيبة مش موجودة أو مقفولة أو مش بتاعة البائع ده
    Task<int?> GetStockForSellerAsync(int variantId, int productId, int sellerId);
    Task<int> AddStockAsync(int variantId, int productId, int sellerId, int delta);
    Task<int> SetStockAsync(int variantId, int productId, int sellerId, int quantity);

    // بتخلي Product.StockQuantity = مجموع التركيبات الفعّالة
    Task SyncProductStockAsync(int productId);
    // بالقيم والخيارات والصور (للقراءة بس)، لعرض السلة والطلبات
    Task<List<ProductVariant>> GetWithValuesByIdsAsync(IReadOnlyCollection<int> ids);
    // Tracked، بالقيم والخيارات (لخصم المخزون وبناء نص الاختيار)
    Task<List<ProductVariant>> GetTrackedWithValuesByIdsAsync(IReadOnlyCollection<int> ids);
    // التركيبات الفعّالة اللي كميتها قليلة (بالقيم والخيارات)، مرتبة بالأقل أولًا
    Task<List<ProductVariant>> GetLowStockForSellerAsync(int sellerId, int lowThreshold, int take);

    // عدد التركيبات النافدة والقليلة لكل المنتجات (للبطاقات في النظرة العامة)
    Task<(int OutOfStock, int LowStock)> GetVariantStockSummaryForSellerAsync(int sellerId, int lowThreshold);

}