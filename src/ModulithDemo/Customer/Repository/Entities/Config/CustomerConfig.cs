namespace Adnc.Modulith.Customer.Repository.Entities.Config;

internal class CustomerConfig : AbstractEntityTypeConfiguration<Customer>
{
    public override void Configure(EntityTypeBuilder<Customer> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Account).HasMaxLength(Customer.Account_MaxLength);
        builder.Property(x => x.Nickname).HasMaxLength(Customer.Nickname_MaxLength);
    }
}
