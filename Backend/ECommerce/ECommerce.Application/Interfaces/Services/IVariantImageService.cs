using ECommerce.Application.DTOs.Order;

namespace ECommerce.Application.Interfaces.Services;

public interface IVariantImageService
{
    // بتستبدل صورة بنود الطلب بصورة اللون المختار (لو القيمة مربوطة بصورة)،
    // والباقي بيفضل بصورة المنتج الرئيسية
    Task ApplyAsync(IEnumerable<OrderItemDto> items);
}