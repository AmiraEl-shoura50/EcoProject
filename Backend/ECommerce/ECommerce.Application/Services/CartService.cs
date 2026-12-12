using AutoMapper;
using ECommerce.Application.Common;
using ECommerce.Application.DTOs.Cart;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Interfaces.Services;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class CartService : ICartService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPricingService _pricingService;

    public CartService(IUnitOfWork unitOfWork, IMapper mapper, IPricingService pricingService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _pricingService = pricingService;
    }

    public async Task<CartDto> GetByCustomerIdAsync(int customerId)
    {
        var cart = await GetOrCreateCartAsync(customerId);

        // التركيبات (بقيمها وصورها) بتتحمّل مرة واحدة وتتستخدم في التنضيف والعرض
        var variantIds = cart.Items.Where(i => i.VariantId != 0).Select(i => i.VariantId).Distinct().ToList();
        var variants = (await _unitOfWork.Variants.GetWithValuesByIdsAsync(variantIds)).ToDictionary(v => v.Id);

        var removedCount = await RemoveUnavailableItemsAsync(cart, variants);
        var dto = _mapper.Map<CartDto>(cart);

        if (dto.Items.Count > 0)
        {
            var book = await _pricingService.LoadAsync();

            foreach (var item in dto.Items)
            {
                var cartItem = cart.Items.First(i => i.ProductId == item.ProductId && i.VariantId == item.VariantId);
                var product = cartItem.Product;
                var price = book.GetPrice(product);

                item.OriginalUnitPrice = product.Price;
                item.UnitPrice = price.Final;

                if (cartItem.VariantId != 0 && variants.TryGetValue(cartItem.VariantId, out var variant))
                {
                    item.OptionsText = VariantInfo.OptionsText(variant);
                    item.ProductImageUrl = VariantInfo.ImageUrl(variant) ?? item.ProductImageUrl;
                    item.AvailableStock = variant.StockQuantity;
                }
                else
                {
                    item.AvailableStock = product.StockQuantity;
                }
            }

            dto.TotalPrice = dto.Items.Sum(i => i.Subtotal);
        }

        dto.RemovedCount = removedCount;
        return dto;
    }

    public async Task<bool> AddItemAsync(int customerId, AddToCartDto dto)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(dto.ProductId);
        if (product is null) return false;
        if ((await _unitOfWork.Products.GetUnavailableIdsAsync(new[] { dto.ProductId })).Count > 0) return false;
        if (dto.Quantity <= 0) return false;

        var available = await GetAvailableStockAsync(product, dto.VariantId);
        if (available is null || dto.Quantity > available) return false;

        var cart = await GetOrCreateCartAsync(customerId);

        var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == dto.ProductId && i.VariantId == dto.VariantId);
        if (existingItem is not null)
        {
            var newQuantity = existingItem.Quantity + dto.Quantity;
            if (newQuantity > available) return false;

            existingItem.Quantity = newQuantity;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = dto.ProductId,
                VariantId = dto.VariantId,
                Quantity = dto.Quantity
            });
        }

        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateItemAsync(int customerId, int productId, int variantId, UpdateCartItemDto dto)
    {
        var cart = await _unitOfWork.Carts.GetByCustomerIdAsync(customerId);
        if (cart is null) return false;

        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId && i.VariantId == variantId);
        if (item is null) return false;

        var available = await GetAvailableStockAsync(item.Product, variantId);
        if (available is null || dto.Quantity <= 0 || dto.Quantity > available) return false;

        item.Quantity = dto.Quantity;
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveItemAsync(int customerId, int productId, int variantId)
    {
        var cart = await _unitOfWork.Carts.GetByCustomerIdAsync(customerId);
        if (cart is null) return false;

        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId && i.VariantId == variantId);
        if (item is null) return false;

        cart.Items.Remove(item);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    // المخزون المتاح للسطر: مخزون التركيبة لو المنتج له خيارات، وإلا مخزون المنتج.
    // بترجّع null لو الاختيار غير صالح (مفيش تركيبة، أو مقفولة، أو مش بتاعة المنتج، أو اختيار لمنتج من غير خيارات)
    private async Task<int?> GetAvailableStockAsync(Product product, int variantId)
    {
        if (!product.HasOptions)
            return variantId == 0 ? product.StockQuantity : null;

        if (variantId <= 0) return null;

        var variant = (await _unitOfWork.Variants.GetByIdsAsync(new[] { variantId })).FirstOrDefault();
        if (variant is null || variant.ProductId != product.Id || !variant.IsActive) return null;

        return variant.StockQuantity;
    }

    // بتشيل السطور اللي بقت غير صالحة، وبترجّع عددها
    private async Task<int> RemoveUnavailableItemsAsync(Cart cart, Dictionary<int, ProductVariant> variants)
    {
        if (cart.Items.Count == 0) return 0;

        var hidden = await _unitOfWork.Products.GetUnavailableIdsAsync(cart.Items.Select(i => i.ProductId).ToList());

        bool IsInvalid(CartItem item)
        {
            if (hidden.Contains(item.ProductId)) return true;

            if (item.Product.HasOptions)
            {
                return item.VariantId == 0
                    || !variants.TryGetValue(item.VariantId, out var variant)
                    || variant.ProductId != item.ProductId
                    || !variant.IsActive;
            }

            return item.VariantId != 0; // الخيارات اتشالت من المنتج
        }

        var toRemove = cart.Items.Where(IsInvalid).ToList();
        if (toRemove.Count == 0) return 0;

        foreach (var item in toRemove) cart.Items.Remove(item);

        await _unitOfWork.SaveChangesAsync();
        return toRemove.Count;
    }

    private async Task<Cart> GetOrCreateCartAsync(int customerId)
    {
        var cart = await _unitOfWork.Carts.GetByCustomerIdAsync(customerId);
        if (cart is not null) return cart;

        cart = new Cart { CustomerId = customerId };
        await _unitOfWork.Carts.AddAsync(cart);
        await _unitOfWork.SaveChangesAsync();

        return cart;
    }
}