using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Domain.Entities
{
    public class Product
    {
        public int Id { get; set; }

        public int SellerId { get; set; }
        public Seller Seller { get; set; } = null!;

        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public string Description { get; set; } = string.Empty;
        public float Rating { get; set; }
        public int ReviewsCount { get; set; }
        public string? ImageUrl { get; set; }
        // بيتحدّث مع StockQuantity في RecalculateStock (الخطوة 2)، ومبيتعدّلش من أي مكان تاني
        public bool HasOptions { get; set; }
        // Concurrency Token: SQL Server بيغيّره تلقائيًا مع كل تعديل على الصف
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        public ICollection<ProductOption> Options { get; set; } = new List<ProductOption>();
        public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
        public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
        public bool IsHiddenBySeller { get; set; }   // أخفاه صاحبه
        public bool IsHiddenByAdmin { get; set; }    // أخفته الإدارة (البائع مش بيقدر يلغيه)
    }
}
