using ECommerce.Application.DTOs.Common;
using ECommerce.Application.DTOs.Product;

namespace ECommerce.Application.Interfaces.Services;

public interface IProductService
{
    Task<IEnumerable<ProductDto>> GetAllAsync();
    Task<ProductDto?> GetByIdAsync(int id, int? viewerSellerId = null, bool isAdmin = false);
    Task<IEnumerable<ProductDto>> GetByCategoryAsync(int categoryId);
    Task<ProductDto> CreateAsync(CreateProductDto dto, int sellerId); // ✅ sellerId بقى بارامتر منفصل
    Task<bool> UpdateAsync(int id, UpdateProductDto dto, int sellerId); // ✅ كمان هنا عشان نتأكد إنه صاحب المنتج
    Task<DeleteProductResult> DeleteAsync(int id, int sellerId);

    Task<PaginatedResultDto<ProductDto>> SearchAsync(ProductQueryParams queryParams);

    Task<DeleteProductsResultDto> DeleteManyAsync(List<int> productIds, int sellerId);

    Task<PaginatedResultDto<ProductDto>> GetOffersAsync(ProductQueryParams queryParams);
    Task<StockSummaryDto> GetStockSummaryAsync(int sellerId);
    Task<int?> UpdateStockAsync(int productId, int sellerId, UpdateStockDto dto);
    Task<ProductDto?> SaveOptionsAsync(int productId, int sellerId, SaveProductOptionsDto dto);
    Task<VariantStockResultDto?> UpdateVariantStockAsync(int productId, int variantId, int sellerId, UpdateStockDto dto);
    Task<IEnumerable<ProductDto>> GetBestSellersAsync(int take);
}