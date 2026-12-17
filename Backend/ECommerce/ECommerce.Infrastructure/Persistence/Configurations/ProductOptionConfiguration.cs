using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.Infrastructure.Persistence.Configurations;

public class ProductOptionConfiguration : IEntityTypeConfiguration<ProductOption>
{
    public void Configure(EntityTypeBuilder<ProductOption> builder)
    {
        builder.Property(o => o.Name).IsRequired().HasMaxLength(50);

        builder.HasOne(o => o.Product)
            .WithMany(p => p.Options)
            .HasForeignKey(o => o.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(o => new { o.ProductId, o.Name }).IsUnique();
    }
}

public class ProductOptionValueConfiguration : IEntityTypeConfiguration<ProductOptionValue>
{
    public void Configure(EntityTypeBuilder<ProductOptionValue> builder)
    {
        builder.Property(v => v.Value).IsRequired().HasMaxLength(50);

        builder.HasOne(v => v.Option)
            .WithMany(o => o.Values)
            .HasForeignKey(v => v.OptionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict: لتفادي Multiple Cascade Paths، وفك الربط بيتم في ProductImageService
        builder.HasOne(v => v.Image)
            .WithMany()
            .HasForeignKey(v => v.ProductImageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(v => new { v.OptionId, v.Value }).IsUnique();
    }
}

public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.HasOne(v => v.Product)
            .WithMany(p => p.Variants)
            .HasForeignKey(v => v.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.Option1Value)
            .WithMany()
            .HasForeignKey(v => v.Option1ValueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.Option2Value)
            .WithMany()
            .HasForeignKey(v => v.Option2ValueId)
            .OnDelete(DeleteBehavior.Restrict);


        builder.HasIndex(v => new { v.ProductId, v.Option1ValueId, v.Option2ValueId }).IsUnique();
        builder.HasIndex(v => new { v.ProductId, v.Option1ValueId, v.Option2ValueId })
       .IsUnique()
       .HasFilter(null);

        builder.Property(v => v.RowVersion).IsRowVersion(); 
    }
}