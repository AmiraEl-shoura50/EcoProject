namespace ECommerce.Application.DTOs.Product;

public class LowStockVariantDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductImageUrl { get; set; }
    public int VariantId { get; set; }
    public string OptionsText { get; set; } = string.Empty; // "اللون: أحمر · المقاس: M"
    public int StockQuantity { get; set; }
}