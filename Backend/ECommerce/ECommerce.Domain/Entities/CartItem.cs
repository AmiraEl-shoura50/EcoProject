using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Domain.Entities
{
    public class CartItem
    {
        public int CartId { get; set; }
        public Cart Cart { get; set; } = null!;

        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        // 0 = منتج من غير خيارات. مفيش FK عمدًا، لأن الصف 0 مش موجود في ProductVariants
        public int VariantId { get; set; }
        public int Quantity { get; set; }
    }
}
