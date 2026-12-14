namespace Adnc.Modulith.Customer.Repository.Entities;

internal class Customer : EfFullAuditEntity
{
    public const int Account_MaxLength = 32;
    public const int Nickname_MaxLength = 32;

    public string Account { get; set; } = string.Empty;

    public string Nickname { get; set; } = string.Empty;

    public decimal Balance { get; set; }
}
