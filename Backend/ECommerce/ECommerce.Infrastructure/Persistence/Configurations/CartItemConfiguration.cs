using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.Infrastructure.Persistence.Configurations
{
    public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
    {
        public void Configure(EntityTypeBuilder<CartItem> builder)
        {
            // VariantId دخل في المفتاح: نفس المنتج بلون/مقاس مختلف = سطر مختلف في السلة
            builder.HasKey(ci => new { ci.CartId, ci.ProductId, ci.VariantId });

            builder.HasOne(ci => ci.Cart)
                .WithMany(c => c.Items)
                .HasForeignKey(ci => ci.CartId);

            builder.HasOne(ci => ci.Product)
                .WithMany()
                .HasForeignKey(ci => ci.ProductId)
                .OnDelete(DeleteBehavior.Restrict); // منمنعش حذف Product وهو موجود في كارت حد

            // للبحث عن سلات فيها تركيبة اتقفلت أو اتمسحت
            builder.HasIndex(ci => ci.VariantId);
        }
    }
}