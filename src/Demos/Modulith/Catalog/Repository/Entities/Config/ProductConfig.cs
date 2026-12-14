namespace Adnc.Modulith.Catalog.Repository.Entities.Config;

internal class ProductConfig : AbstractEntityTypeConfiguration<Product>
{
    public override void Configure(EntityTypeBuilder<Product> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Name).HasMaxLength(Product.Name_MaxLength);
    }
}
