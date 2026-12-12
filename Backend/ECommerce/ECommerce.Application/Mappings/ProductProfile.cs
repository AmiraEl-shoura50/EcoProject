using AutoMapper;
using ECommerce.Application.DTOs.Product;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Mappings;

public class ProductProfile : Profile
{
    public ProductProfile()
    {
        CreateMap<Product, ProductDto>()
            .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category.Name))
            .ForMember(dest => dest.SellerStoreName, opt => opt.MapFrom(src => src.Seller.StoreName))
            .ForMember(dest => dest.IsCategoryHidden, opt => opt.MapFrom(src =>
                src.Category.IsHiddenBySeller || src.Category.IsHiddenByAdmin ||
                (src.Category.ParentCategory != null &&
                 (src.Category.ParentCategory.IsHiddenBySeller || src.Category.ParentCategory.IsHiddenByAdmin))))
            // المقفول مبيظهرش لحد (لا عميل ولا بائع): الخيار الظاهر هو اللي فيه قيمة فعّالة
            .ForMember(dest => dest.Options, opt => opt.MapFrom(src =>
                src.Options.Where(o => o.Values.Any(v => v.IsActive)).OrderBy(o => o.SortOrder)))
            .ForMember(dest => dest.Variants, opt => opt.MapFrom(src =>
                src.Variants.Where(v => v.IsActive).OrderBy(v => v.Id)));

        CreateMap<ProductOption, ProductOptionDto>()
            .ForMember(dest => dest.Values, opt => opt.MapFrom(src =>
                src.Values.Where(v => v.IsActive).OrderBy(v => v.SortOrder)));

        CreateMap<ProductOptionValue, ProductOptionValueDto>()
            .ForMember(dest => dest.ImageId, opt => opt.MapFrom(src => src.ProductImageId));

        CreateMap<ProductVariant, ProductVariantDto>();

        CreateMap<CreateProductDto, Product>()
             .ForMember(dest => dest.ImageUrl, opt => opt.Ignore()); // بنحطها يدوي في الـ Service

        CreateMap<UpdateProductDto, Product>()
            .ForMember(dest => dest.ImageUrl, opt => opt.Ignore());

        CreateMap<ProductImage, ProductImageDto>()
           .ForMember(dest => dest.Url, opt => opt.MapFrom(src => src.ImageUrl));
    }
}