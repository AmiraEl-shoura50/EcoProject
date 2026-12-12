namespace ECommerce.Application.DTOs.Cart;

public class AddToCartDto
{
    public int ProductId { get; set; }
    public int VariantId { get; set; } // 0 = منتج من غير خيارات
    public int Quantity { get; set; }
}