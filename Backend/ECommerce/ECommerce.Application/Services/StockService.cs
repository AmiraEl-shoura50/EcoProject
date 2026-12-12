using ECommerce.Application.Common;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Interfaces.Services;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class StockService : IStockService
{
    private readonly IUnitOfWork _unitOfWork;

    public StockService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Dictionary<int, string>?> TryDeductAsync(IReadOnlyCollection<CartItem> items)
    {
        var variantIds = items.Where(i => i.VariantId != 0).Select(i => i.VariantId).Distinct().ToList();
        var variants = (await _unitOfWork.Variants.GetTrackedWithValuesByIdsAsync(variantIds))
            .ToDictionary(v => v.Id);

        // ===== مرحلة التحقق: مفيش أي تعديل قبل ما كل السطور تتأكد =====
        foreach (var item in items)
        {
            var product = item.Product;

            if (product.HasOptions)
            {
                if (!variants.TryGetValue(item.VariantId, out var variant)
                    || variant.ProductId != product.Id
                    || !variant.IsActive
                    || variant.StockQuantity < item.Quantity)
                    return null;
            }
            else if (item.VariantId != 0 || product.StockQuantity < item.Quantity)
            {
                return null;
            }
        }

        // ===== مرحلة الخصم =====
        var texts = new Dictionary<int, string>();

        foreach (var item in items)
        {
            item.Product.StockQuantity -= item.Quantity;

            if (item.VariantId != 0)
            {
                var variant = variants[item.VariantId];
                variant.StockQuantity -= item.Quantity;
                texts[variant.Id] = VariantInfo.OptionsText(variant);
            }
        }

        return texts;
    }

    public async Task RestoreAsync(IEnumerable<OrderItem> items)
    {
        var list = items.ToList();

        var variantIds = list.Where(i => i.VariantId != 0).Select(i => i.VariantId).Distinct().ToList();
        var variants = (await _unitOfWork.Variants.GetByIdsAsync(variantIds)).ToDictionary(v => v.Id);

        foreach (var item in list)
        {
            if (item.VariantId == 0)
            {
                // طلب قديم من غير خيارات: لو المنتج بقى له خيارات مفيش تركيبة نرجّع لها
                if (!item.Product.HasOptions) item.Product.StockQuantity += item.Quantity;
                continue;
            }

            if (!variants.TryGetValue(item.VariantId, out var variant)) continue;

            variant.StockQuantity += item.Quantity;

            // التركيبة المقفولة خارج مجموع المنتج، فمنزوّدش عليه
            if (variant.IsActive) item.Product.StockQuantity += item.Quantity;
        }
    }
}