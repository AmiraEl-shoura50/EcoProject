using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Domain.Entities;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Repositories;

public class ProductVariantRepository : GenericRepository<ProductVariant>, IProductVariantRepository
{
    public ProductVariantRepository(AppDbContext context) : base(context) { }

    public async Task<List<ProductVariant>> GetByIdsAsync(IReadOnlyCollection<int> ids)
        => await _dbSet.Where(v => ids.Contains(v.Id)).ToListAsync();

    public async Task<HashSet<int>> GetOrderedVariantIdsAsync(IReadOnlyCollection<int> variantIds)
    {
        if (variantIds.Count == 0) return new HashSet<int>();

        var ids = await _context.OrderItems
            .Where(i => variantIds.Contains(i.VariantId))
            .Select(i => i.VariantId)
            .Distinct()
            .ToListAsync();

        return ids.ToHashSet();
    }

    private IQueryable<ProductVariant> OwnedActive(int variantId, int productId, int sellerId)
        => _dbSet.Where(v => v.Id == variantId && v.ProductId == productId
                             && v.IsActive && v.Product.SellerId == sellerId);

    public async Task<int?> GetStockForSellerAsync(int variantId, int productId, int sellerId)
        => await OwnedActive(variantId, productId, sellerId)
            .AsNoTracking()
            .Select(v => (int?)v.StockQuantity)
            .FirstOrDefaultAsync();

    // الإضافة جوه الداتابيز (Stock = Stock + X)، فمفيش طلب عميل بيتضيّع لو حصل في نفس اللحظة
    public async Task<int> AddStockAsync(int variantId, int productId, int sellerId, int delta)
        => await OwnedActive(variantId, productId, sellerId)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.StockQuantity, v => v.StockQuantity + delta));

    public async Task<int> SetStockAsync(int variantId, int productId, int sellerId, int quantity)
        => await OwnedActive(variantId, productId, sellerId)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.StockQuantity, quantity));

    public async Task SyncProductStockAsync(int productId)
    {
        var total = await _dbSet
            .Where(v => v.ProductId == productId && v.IsActive)
            .SumAsync(v => v.StockQuantity);

        await _context.Products
            .Where(p => p.Id == productId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, total));
    }
    public async Task<List<ProductVariant>> GetWithValuesByIdsAsync(IReadOnlyCollection<int> ids)
    {
        if (ids.Count == 0) return new List<ProductVariant>();

        return await _dbSet
            .AsNoTracking()
            .Include(v => v.Option1Value).ThenInclude(x => x.Option)
            .Include(v => v.Option1Value).ThenInclude(x => x.Image)
            .Include(v => v.Option2Value).ThenInclude(x => x!.Option)
            .Include(v => v.Option2Value).ThenInclude(x => x!.Image)
            .AsSplitQuery()
            .Where(v => ids.Contains(v.Id))
            .ToListAsync();
    }
    public async Task<List<ProductVariant>> GetTrackedWithValuesByIdsAsync(IReadOnlyCollection<int> ids)
    {
        if (ids.Count == 0) return new List<ProductVariant>();

        return await _dbSet
            .Include(v => v.Option1Value).ThenInclude(x => x.Option)
            .Include(v => v.Option2Value).ThenInclude(x => x!.Option)
            .Where(v => ids.Contains(v.Id))
            .ToListAsync();
    }
    public async Task<List<ProductVariant>> GetLowStockForSellerAsync(int sellerId, int lowThreshold, int take)
    => await _dbSet
        .AsNoTracking()
        .Include(v => v.Product)
        .Include(v => v.Option1Value).ThenInclude(x => x.Option)
        .Include(v => v.Option2Value).ThenInclude(x => x!.Option)
        .Where(v => v.Product.SellerId == sellerId && v.IsActive
                    && v.Product.HasOptions && v.StockQuantity <= lowThreshold)
        .OrderBy(v => v.StockQuantity).ThenBy(v => v.ProductId).ThenBy(v => v.Id)
        .Take(take)
        .AsSplitQuery()
        .ToListAsync();

    public async Task<(int OutOfStock, int LowStock)> GetVariantStockSummaryForSellerAsync(int sellerId, int lowThreshold)
    {
        var baseQuery = _dbSet.Where(v => v.Product.SellerId == sellerId && v.IsActive && v.Product.HasOptions);

        var outOfStock = await baseQuery.CountAsync(v => v.StockQuantity <= 0);
        var lowStock = await baseQuery.CountAsync(v => v.StockQuantity > 0 && v.StockQuantity <= lowThreshold);

        return (outOfStock, lowStock);
    }
}