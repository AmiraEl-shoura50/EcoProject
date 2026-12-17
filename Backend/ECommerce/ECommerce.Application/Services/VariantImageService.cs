using ECommerce.Application.Common;
using ECommerce.Application.DTOs.Order;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Interfaces.Services;

namespace ECommerce.Application.Services;

public class VariantImageService : IVariantImageService
{
    private readonly IUnitOfWork _unitOfWork;

    public VariantImageService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task ApplyAsync(IEnumerable<OrderItemDto> items)
    {
        var withVariant = items.Where(i => i.VariantId != 0).ToList();
        if (withVariant.Count == 0) return;

        // كل التركيبات في استعلام واحد (بقيمها وصورها)
        var variantIds = withVariant.Select(i => i.VariantId).Distinct().ToList();
        var variants = (await _unitOfWork.Variants.GetWithValuesByIdsAsync(variantIds))
            .ToDictionary(v => v.Id);

        foreach (var item in withVariant)
        {
            if (variants.TryGetValue(item.VariantId, out var variant) &&
                VariantInfo.ImageUrl(variant) is { } url)
            {
                item.ProductImageUrl = url;
            }
        }
    }
}