namespace ECommerce.Application.DTOs.Cart;

public class CartItemDto
{
    public int ProductId { get; set; }
    public int VariantId { get; set; }           // 0 = من غير خيارات
    public string ProductName { get; set; } = string.Empty;
    public string? ProductImageUrl { get; set; } // صورة اللون المختار لو موجودة، وإلا صورة المنتج
    public string? OptionsText { get; set; }     // "اللون: أحمر · المقاس: M"

    public decimal OriginalUnitPrice { get; set; } // السعر قبل الخصم
    public decimal UnitPrice { get; set; }         // السعر بعد الخصم (اللي بيتحاسب بيه)

    public int Quantity { get; set; }
    public int AvailableStock { get; set; }        // أقصى كمية ممكن يطلبها العميل لهذا السطر
    public decimal Subtotal => UnitPrice * Quantity;
}