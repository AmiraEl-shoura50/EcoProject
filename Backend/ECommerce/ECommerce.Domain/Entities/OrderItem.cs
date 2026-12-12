using System;
using System.Collections.Generic;
using System.Text;

namespace ECommerce.Domain.Entities
{
    public class OrderItem
    {
        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;

        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        public int VariantId { get; set; }          // 0 = من غير خيارات
        public string? OptionsText { get; set; }    // نص ثابت وقت الشراء: "اللون: أحمر · المقاس: M"
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
