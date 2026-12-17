
namespace ECommerce.Application.DTOs.Product;

public class StockSummaryDto
{
    public int OutOfStock { get; set; }
    public int LowStock { get; set; }
    public int HiddenCount { get; set; }

    // تركيبات (للمنتجات اللي ليها خيارات)
    public int VariantOutOfStock { get; set; }
    public int VariantLowStock { get; set; }
    public List<LowStockVariantDto> LowStockVariants { get; set; } = new();
}