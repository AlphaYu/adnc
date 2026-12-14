namespace Adnc.Modulith.Customer.Repository.Entities.Config;

internal class TransactionLogConfig : AbstractEntityTypeConfiguration<TransactionLog>
{
    public override void Configure(EntityTypeBuilder<TransactionLog> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Account).HasMaxLength(TransactionLog.Account_MaxLength);
        builder.Property(x => x.Remark).HasMaxLength(TransactionLog.Remark_MaxLength);
    }
}
