namespace ECommerce.Domain.Entities;

public class ProductOption
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public string Name { get; set; } = string.Empty; // "اللون" / "المقاس"
    public int SortOrder { get; set; }               // 0 = الخيار الأول، 1 = الثاني

    public ICollection<ProductOptionValue> Values { get; set; } = new List<ProductOptionValue>();
}