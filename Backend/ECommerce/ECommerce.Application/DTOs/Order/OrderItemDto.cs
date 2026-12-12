

namespace ECommerce.Application.DTOs.Order;

public class OrderItemDto
{
    public int ProductId { get; set; }
    public int VariantId { get; set; }           // 0 = من غير خيارات
    public string ProductName { get; set; } = string.Empty;
    public string? ProductImageUrl { get; set; }
    public string? OptionsText { get; set; }     // "اللون: أحمر · المقاس: M" (نص ثابت وقت الشراء)
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => UnitPrice * Quantity;
    public bool IsReviewed { get; set; }
}