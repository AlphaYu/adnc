namespace Adnc.Modulith.Customer.Repository.Entities;

internal class TransactionLog : EfFullAuditEntity
{
    public const int Account_MaxLength = 32;
    public const int Remark_MaxLength = 128;

    public long CustomerId { get; set; }

    public string Account { get; set; } = string.Empty;

    public ExchangeBehavior ExchangeType { get; set; }

    public ExchageStatus ExchageStatus { get; set; }

    public decimal ChangingAmount { get; set; }

    public decimal Amount { get; set; }

    public decimal ChangedAmount { get; set; }

    public string Remark { get; set; } = string.Empty;
}

internal enum ExchangeBehavior
{
    Recharge = 8000,
    Order = 8008
}

internal enum ExchageStatus
{
    Processing = 2000,
    Finished = 2008,
    Failed = 2016
}
