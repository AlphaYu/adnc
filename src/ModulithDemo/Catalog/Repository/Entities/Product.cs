namespace Adnc.Modulith.Catalog.Repository.Entities;

public class Product : EfFullAuditEntity
{
    public const int Name_MaxLength = 64;

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int Stock { get; set; }
}
