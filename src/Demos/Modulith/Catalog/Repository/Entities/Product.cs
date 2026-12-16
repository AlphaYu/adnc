namespace Adnc.Modulith.Catalog.Repository.Entities;

internal class Product : FullAuditEntity
{
    public const int Name_MaxLength = 64;

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int Stock { get; set; }
}
