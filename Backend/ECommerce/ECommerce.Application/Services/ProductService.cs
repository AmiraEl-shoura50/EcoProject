using AutoMapper;
using ECommerce.Application.Common;
using ECommerce.Application.Constants;
using ECommerce.Application.DTOs.Common;
using ECommerce.Application.DTOs.Product;
using ECommerce.Application.Interfaces.Repositories;
using ECommerce.Application.Interfaces.Services;
using ECommerce.Application.Pricing;
using ECommerce.Domain.Entities;


namespace ECommerce.Application.Services;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFileStorageService _fileStorageService;
    private readonly IPricingService _pricingService;

    private const int BestSellersDays = 90;
    public ProductService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IFileStorageService fileStorageService,
        IPricingService pricingService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _fileStorageService = fileStorageService;
        _pricingService = pricingService;
    }

    public async Task<IEnumerable<ProductDto>> GetAllAsync()
    {
        var products = await _unitOfWork.Products.GetAllAsync();
        var dtos = _mapper.Map<List<ProductDto>>(products);
        await ApplyDiscountsAsync(dtos);
        return dtos;
    }

    public async Task<ProductDto?> GetByIdAsync(int id, int? viewerSellerId = null, bool isAdmin = false)
    {
        var product = await _unitOfWork.Products.GetWithDetailsAsync(id);
        if (product is null) return null;
        if (!ProductVisibility.IsVisible(product) && !isAdmin && product.SellerId != viewerSellerId) return null;
        if (product is null) return null;

        var dto = _mapper.Map<ProductDto>(product);
        await ApplyDiscountsAsync(new[] { dto });
        return dto;
    }

    public async Task<IEnumerable<ProductDto>> GetByCategoryAsync(int categoryId)
    {
        var products = await _unitOfWork.Products.GetByCategoryAsync(categoryId);
        var dtos = _mapper.Map<List<ProductDto>>(products);
        await ApplyDiscountsAsync(dtos);
        return dtos;
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto, int sellerId)
    {
        var product = _mapper.Map<Product>(dto);
        product.SellerId = sellerId;

        if (dto.Image is not null)
        {
            using var stream = dto.Image.OpenReadStream();
            product.ImageUrl = await _fileStorageService.UploadImageAsync(
                stream, dto.Image.FileName, "products");
        }

        await _unitOfWork.Products.AddAsync(product);
        await _unitOfWork.SaveChangesAsync();

        var created = await _unitOfWork.Products.GetWithDetailsAsync(product.Id);
        var result = _mapper.Map<ProductDto>(created);
        await ApplyDiscountsAsync(new[] { result });
        return result;
    }

    public async Task<bool> UpdateAsync(int id, UpdateProductDto dto, int sellerId)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id);
        if (product is null) return false;

        if (product.SellerId != sellerId) return false;

        if (dto.Image is not null)
        {
            if (!string.IsNullOrEmpty(product.ImageUrl))
            {
                var oldPublicId = _fileStorageService.ExtractPublicId(product.ImageUrl);
                await _fileStorageService.DeleteImageAsync(oldPublicId);
            }

            using var stream = dto.Image.OpenReadStream();
            product.ImageUrl = await _fileStorageService.UploadImageAsync(
                stream, dto.Image.FileName, "products");
        }

        product.Name = dto.Name;
        product.Description = dto.Description;
        product.Price = dto.Price;
        // مخزون المنتج اللي له خيارات = مجموع التركيبات، فمبيتعدّلش من هنا
        if (!product.HasOptions) product.StockQuantity = dto.StockQuantity;
        product.CategoryId = dto.CategoryId;

        _unitOfWork.Products.Update(product);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<DeleteProductResult> DeleteAsync(int id, int sellerId)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id);
        if (product is null || product.SellerId != sellerId) return DeleteProductResult.NotFound;

        var hasOrders = (await _unitOfWork.Orders.FindAsync(o => o.Items.Any(i => i.ProductId == id))).Any();
        if (hasOrders) return DeleteProductResult.HasOrders;

        var cartItems = await _unitOfWork.CartItems.FindAsync(ci => ci.ProductId == id);
        foreach (var item in cartItems) _unitOfWork.CartItems.Delete(item);

        var wishlistItems = await _unitOfWork.WishlistItems.FindAsync(wi => wi.ProductId == id);
        foreach (var item in wishlistItems) _unitOfWork.WishlistItems.Delete(item);

        var imageUrl = product.ImageUrl;
        var galleryUrls = (await _unitOfWork.ProductImages.GetByProductAsync(id)).Select(i => i.ImageUrl).ToList();
        _unitOfWork.Products.Delete(product);
        await _unitOfWork.SaveChangesAsync();

        if (!string.IsNullOrEmpty(imageUrl))
        {
            var publicId = _fileStorageService.ExtractPublicId(imageUrl);
            await _fileStorageService.DeleteImageAsync(publicId);
        }
        // الصورة الرئيسية بتتمسح في الكود الحالي، فبنستثنيها ونمسح الباقي
        foreach (var url in galleryUrls.Where(u => u != product.ImageUrl))
        {
            try { await _fileStorageService.DeleteImageAsync(_fileStorageService.ExtractPublicId(url)); }
            catch { /* مش حرج */ }
        }
        return DeleteProductResult.Deleted;
    }

    public async Task<DeleteProductsResultDto> DeleteManyAsync(List<int> productIds, int sellerId)
    {
        var result = new DeleteProductsResultDto();

        foreach (var id in productIds.Distinct())
        {
            switch (await DeleteAsync(id, sellerId))
            {
                case DeleteProductResult.Deleted:
                    result.DeletedCount++;
                    break;
                case DeleteProductResult.HasOrders:
                    result.BlockedCount++;
                    break;
            }
        }

        return result;
    }

    public async Task<PaginatedResultDto<ProductDto>> SearchAsync(ProductQueryParams queryParams)
    {
        var (items, totalCount) = await _unitOfWork.Products.SearchAsync(queryParams);
        var dtos = _mapper.Map<List<ProductDto>>(items);
        await ApplyDiscountsAsync(dtos);

        return new PaginatedResultDto<ProductDto>
        {
            Items = dtos,
            PageNumber = queryParams.PageNumber,
            PageSize = queryParams.PageSize,
            TotalCount = totalCount
        };
    }

    // بيحسب الخصم لكل المنتجات في استعلامين بس (الخصومات السارية والأقسام)

    private async Task ApplyDiscountsAsync(IEnumerable<ProductDto> dtos)
    {
        var list = dtos.ToList();
        if (list.Count == 0) return;

        var book = await _pricingService.LoadAsync();
        ApplyDiscounts(list, book);
    }

    private static void ApplyDiscounts(IEnumerable<ProductDto> dtos, PriceBook book)
    {
        foreach (var dto in dtos)
        {
            var price = book.GetPrice(dto.Id, dto.CategoryId, dto.SellerId, dto.Price);
            if (!price.HasDiscount) continue;

            dto.DiscountedPrice = price.Final;
            dto.DiscountPercent = price.Percent;
            dto.DiscountEndDate = price.EndDate;
        }
    }
    // المنتجات اللي عليها خصم ساري فعلًا، بالترتيب والترقيم على الأسعار بعد الخصم
    public async Task<PaginatedResultDto<ProductDto>> GetOffersAsync(ProductQueryParams queryParams)
    {
        var book = await _pricingService.LoadAsync();

        var empty = new PaginatedResultDto<ProductDto>
        {
            PageNumber = queryParams.PageNumber,
            PageSize = queryParams.PageSize,
            TotalCount = 0
        };

        var sellerIds = book.SellerIds;
        if (sellerIds.Count == 0) return empty;

        var infos = await _unitOfWork.Products.GetPricingInfoAsync(sellerIds);

        // نحسب السعر لكل منتج مرشح، ونبقي بس اللي ليه خصم فعلي
        // (خصم مبلغ ثابت أكبر من السعر مثلًا بيتجاهله دفتر الأسعار)
        var deals = infos
            .Select(i => (Info: i, Price: book.GetPrice(i.Id, i.CategoryId, i.SellerId, i.Price)))
            .Where(x => x.Price.HasDiscount);

        var sorted = queryParams.SortBy switch
        {
            "price_asc" => deals.OrderBy(x => x.Price.Final).ThenByDescending(x => x.Info.Id),
            "price_desc" => deals.OrderByDescending(x => x.Price.Final).ThenByDescending(x => x.Info.Id),
            "rating" => deals.OrderByDescending(x => x.Info.Rating).ThenByDescending(x => x.Info.Id),
            "newest" => deals.OrderByDescending(x => x.Info.Id).ThenByDescending(x => x.Info.Id),
            _ => deals.OrderByDescending(x => x.Price.Percent).ThenByDescending(x => x.Info.Id) // الأعلى خصمًا (الافتراضي)
        };

        var ordered = sorted.ToList();
        if (ordered.Count == 0) return empty;

        var pageIds = ordered
            .Skip((queryParams.PageNumber - 1) * queryParams.PageSize)
            .Take(queryParams.PageSize)
            .Select(x => x.Info.Id)
            .ToList();

        // نجيب بس منتجات الصفحة الحالية، وبنحافظ على الترتيب اللي حسبناه
        var products = await _unitOfWork.Products.GetByIdsWithDetailsAsync(pageIds);
        var byId = products.ToDictionary(p => p.Id);

        var dtos = pageIds
            .Where(byId.ContainsKey)
            .Select(id => _mapper.Map<ProductDto>(byId[id]))
            .ToList();

        ApplyDiscounts(dtos, book);

        return new PaginatedResultDto<ProductDto>
        {
            Items = dtos,
            PageNumber = queryParams.PageNumber,
            PageSize = queryParams.PageSize,
            TotalCount = ordered.Count
        };
    }
    public async Task<StockSummaryDto> GetStockSummaryAsync(int sellerId)
    {
        var (outOfStock, lowStock) = await _unitOfWork.Products
            .GetStockSummaryForSellerAsync(sellerId, StockRules.LowStockThreshold);

        var hidden = await _unitOfWork.Products.CountHiddenBySellerAsync(sellerId);

        var (variantOut, variantLow) = await _unitOfWork.Variants
            .GetVariantStockSummaryForSellerAsync(sellerId, StockRules.LowStockThreshold);

        var lowVariants = await _unitOfWork.Variants
            .GetLowStockForSellerAsync(sellerId, StockRules.LowStockThreshold, 10);

        return new StockSummaryDto
        {
            OutOfStock = outOfStock,
            LowStock = lowStock,
            HiddenCount = hidden,
            VariantOutOfStock = variantOut,
            VariantLowStock = variantLow,
            LowStockVariants = lowVariants.Select(v => new LowStockVariantDto
            {
                ProductId = v.ProductId,
                ProductName = v.Product.Name,
                ProductImageUrl = v.Product.ImageUrl,
                VariantId = v.Id,
                OptionsText = VariantInfo.OptionsText(v),
                StockQuantity = v.StockQuantity
            }).ToList()
        };
    }

    // بترجّع الكمية الجديدة، أو null لو المنتج مش موجود أو مش بتاع البائع
    public async Task<int?> UpdateStockAsync(int productId, int sellerId, UpdateStockDto dto)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(productId);
        if (product is null || product.SellerId != sellerId) return null;

        if (product.HasOptions)
            throw new InvalidOperationException("هذا المنتج له خيارات، عدّل مخزون كل تركيبة على حدة");

        var current = await _unitOfWork.Products.GetStockForSellerAsync(productId, sellerId);
        if (current is null) return null;

        if (dto.Mode == "add")
        {
            if ((long)current.Value + dto.Quantity > StockRules.MaxStock)
                throw new InvalidOperationException("الكمية بعد الإضافة تتجاوز الحد الأقصى (1,000,000)");

            await _unitOfWork.Products.AddStockAsync(productId, sellerId, dto.Quantity);
        }
        else
        {
            await _unitOfWork.Products.SetStockAsync(productId, sellerId, dto.Quantity);
        }

        // نقرا الكمية الفعلية من الداتابيز (مش من الحساب) عشان تشمل أي طلبات حصلت في نفس الوقت
        return await _unitOfWork.Products.GetStockForSellerAsync(productId, sellerId);
    }



    public async Task<IEnumerable<ProductDto>> GetBestSellersAsync(int take)
    {
        take = Math.Clamp(take, 1, 20);

        var products = await _unitOfWork.Products.GetBestSellersAsync(take, DateTime.UtcNow.AddDays(-BestSellersDays));
        var dtos = _mapper.Map<List<ProductDto>>(products);
        await ApplyDiscountsAsync(dtos);

        return dtos;
    }

    public async Task<ProductDto?> SaveOptionsAsync(int productId, int sellerId, SaveProductOptionsDto dto)
    {
        dto.Options ??= new();
        dto.Variants ??= new();

        var product = await _unitOfWork.Products.GetWithOptionsAsync(productId);
        if (product is null || product.SellerId != sellerId) return null;

        // الصور المربوطة لازم تكون من معرض المنتج نفسه
        var galleryIds = (await _unitOfWork.ProductImages.GetByProductAsync(productId)).Select(i => i.Id).ToHashSet();
        if (dto.Options.SelectMany(o => o.Values).Any(v => v.ImageId is { } id && !galleryIds.Contains(id)))
            throw new InvalidOperationException("إحدى الصور المربوطة غير موجودة في معرض المنتج");

        var cmp = StringComparer.OrdinalIgnoreCase;

        // ===== 1) الخيارات والقيم: تحديث الموجود، إضافة الجديد، وإعادة فتح أي قيمة مقفولة رجعت =====
        var keptOptions = new List<ProductOption>();
        var keptValues = new HashSet<ProductOptionValue>();
        var valueLookup = new List<Dictionary<string, ProductOptionValue>>(); // نص القيمة -> الكيان، لكل خيار

        for (var i = 0; i < dto.Options.Count; i++)
        {
            var input = dto.Options[i];
            var name = input.Name.Trim();

            var option = input.Id is { } optionId
                ? product.Options.FirstOrDefault(o => o.Id == optionId)
                    ?? throw new InvalidOperationException("أحد الخيارات غير موجود، حدّث الصفحة وحاول مرة أخرى")
                : product.Options.FirstOrDefault(o => cmp.Equals(o.Name, name) && !keptOptions.Contains(o));

            if (option is not null && keptOptions.Contains(option))
                throw new InvalidOperationException("خيار مكرر في الطلب");

            if (option is null)
            {
                option = new ProductOption();
                product.Options.Add(option);
            }

            option.Name = name;
            option.SortOrder = i;
            keptOptions.Add(option);

            var lookup = new Dictionary<string, ProductOptionValue>(cmp);

            for (var j = 0; j < input.Values.Count; j++)
            {
                var valueInput = input.Values[j];
                var text = valueInput.Value.Trim();

                var value = valueInput.Id is { } valueId
                    ? option.Values.FirstOrDefault(v => v.Id == valueId)
                        ?? throw new InvalidOperationException("إحدى القيم غير موجودة، حدّث الصفحة وحاول مرة أخرى")
                    : option.Values.FirstOrDefault(v => cmp.Equals(v.Value, text) && !keptValues.Contains(v));

                if (value is not null && keptValues.Contains(value))
                    throw new InvalidOperationException("قيمة مكررة في الطلب");

                if (value is null)
                {
                    value = new ProductOptionValue();
                    option.Values.Add(value);
                }

                value.Value = text;
                value.SortOrder = j;
                value.IsActive = true;
                value.ProductImageId = valueInput.ImageId;

                keptValues.Add(value);
                lookup[text] = value;
            }

            valueLookup.Add(lookup);
        }

        // ===== 2) التركيبات: تحديث الموجود (حتى المقفول بيتفتح)، وإضافة الجديد =====
        var keptVariants = new HashSet<ProductVariant>();

        foreach (var input in dto.Variants)
        {
            var value1 = valueLookup[0][input.Value1.Trim()];
            var value2 = valueLookup.Count > 1 ? valueLookup[1][input.Value2!.Trim()] : null;

            // القيمة الجديدة Id بتاعها 0، فعمرها ما هتطابق تركيبة قديمة
            var variant = product.Variants.FirstOrDefault(x =>
                x.Option1ValueId == value1.Id && x.Option2ValueId == value2?.Id);

            if (variant is null)
            {
                variant = new ProductVariant { Option1Value = value1, Option2Value = value2 };
                product.Variants.Add(variant);
            }

            variant.StockQuantity = input.StockQuantity;
            variant.IsActive = true;
            keptVariants.Add(variant);
        }

        // ===== 3) اللي اتشال: يتقفل لو اتطلب قبل كده، وإلا يتمسح =====
        var removedVariants = product.Variants.Where(x => x.IsActive && !keptVariants.Contains(x)).ToList();
        var removedValues = product.Options.SelectMany(o => o.Values)
            .Where(v => v.IsActive && !keptValues.Contains(v)).ToList();

        var ordered = await _unitOfWork.Variants.GetOrderedVariantIdsAsync(removedVariants.Select(x => x.Id).ToList());

        foreach (var variant in removedVariants)
        {
            if (ordered.Contains(variant.Id)) variant.IsActive = false;
            else product.Variants.Remove(variant);
        }

        foreach (var value in removedValues)
        {
            var stillReferenced = product.Variants.Any(x =>
                x.Option1ValueId == value.Id || x.Option2ValueId == value.Id);

            if (stillReferenced) value.IsActive = false;
            else value.Option.Values.Remove(value);
        }

        foreach (var option in product.Options.Where(o => o.Values.Count == 0).ToList())
            product.Options.Remove(option);

        // ===== 4) المخزون الكلي والعلامة =====
        product.HasOptions = dto.Options.Count > 0;
        if (product.HasOptions)
            product.StockQuantity = product.Variants.Where(v => v.IsActive).Sum(v => v.StockQuantity);

        await _unitOfWork.SaveChangesAsync();

        var fresh = await _unitOfWork.Products.GetWithDetailsAsync(productId);
        var result = _mapper.Map<ProductDto>(fresh);
        await ApplyDiscountsAsync(new[] { result });
        return result;
    }

    public async Task<VariantStockResultDto?> UpdateVariantStockAsync(
        int productId, int variantId, int sellerId, UpdateStockDto dto)
    {
        var current = await _unitOfWork.Variants.GetStockForSellerAsync(variantId, productId, sellerId);
        if (current is null) return null;

        if (dto.Mode == "add")
        {
            if ((long)current.Value + dto.Quantity > StockRules.MaxStock)
                throw new InvalidOperationException("الكمية بعد الإضافة تتجاوز الحد الأقصى (1,000,000)");

            await _unitOfWork.Variants.AddStockAsync(variantId, productId, sellerId, dto.Quantity);
        }
        else
        {
            await _unitOfWork.Variants.SetStockAsync(variantId, productId, sellerId, dto.Quantity);
        }

        await _unitOfWork.Variants.SyncProductStockAsync(productId);

        return new VariantStockResultDto
        {
            VariantStockQuantity = await _unitOfWork.Variants.GetStockForSellerAsync(variantId, productId, sellerId) ?? 0,
            ProductStockQuantity = await _unitOfWork.Products.GetStockForSellerAsync(productId, sellerId) ?? 0
        };
    }
}