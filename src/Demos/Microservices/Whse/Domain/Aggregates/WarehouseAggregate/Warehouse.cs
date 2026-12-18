namespace Adnc.Demo.Whse.Domain.Aggregates.WarehouseAggregate;

/// <summary>
/// Warehouse shelf
/// </summary>
public class Warehouse : AggregateRootWithBasicAuditInfo
{
    public static readonly int Code_MaxLength = 32;
    public static readonly int Description_MaxLength = 64;

    private Warehouse()
    {
    }

    internal Warehouse(long id, WarehousePosition position)
    {
        Id = id;
        Qty = 0;
        BlockedQty = 0;
        if (position is null)
        {
            throw new DomainValidationException($"{nameof(position)} cannot be null.");
        }

        Position = position;
    }

    public long ProductId { get; private set; }

    public int Qty { get; private set; }

    public int BlockedQty { get; private set; }

    public WarehousePosition Position { get; private set; } = default!;

    /// <summary>
    /// Reserve inventory
    /// </summary>
    /// <param name="needBlockedQty"></param>
    internal void BlockQty(int needBlockedQty)
    {
        if (Qty < needBlockedQty)
        {
            throw new DomainRuleException("Qty<needFreezedQty");
        }

        if (ProductId <= 0)
        {
            throw new DomainValidationException($"{nameof(ProductId)} must be greater than zero.");
        }

        BlockedQty += needBlockedQty;
        Qty -= needBlockedQty;
    }

    /// <summary>
    /// Remove reserved inventory
    /// </summary>
    /// <param name="needRemoveQty"></param>
    internal void RemoveBlockedQty(int needRemoveQty)
    {
        if (BlockedQty < needRemoveQty)
        {
            throw new DomainRuleException("FreezedQty<needUnfreezeQty");
        }

        if (ProductId <= 0)
        {
            throw new DomainValidationException($"{nameof(ProductId)} must be greater than zero.");
        }

        BlockedQty -= needRemoveQty;
        Qty += needRemoveQty;
    }

    /// <summary>
    /// Ship inventory
    /// </summary>
    /// <param name="qty"></param>
    internal void Deliver(int qty)
    {
        if (BlockedQty < qty)
        {
            throw new DomainRuleException("FreezedQty<qty");
        }

        if (ProductId <= 0)
        {
            throw new DomainValidationException($"{nameof(ProductId)} must be greater than zero.");
        }

        BlockedQty -= qty;
    }

    /// <summary>
    /// Stock inventory
    /// </summary>
    /// <param name="qty"></param>
    internal void Entry(int qty)
    {
        if (qty <= 0)
        {
            throw new DomainValidationException($"{nameof(qty)} must be greater than zero.");
        }

        if (ProductId <= 0)
        {
            throw new DomainValidationException($"{nameof(ProductId)} must be greater than zero.");
        }

        Qty += qty;
    }

    /// <summary>
    /// Assign the shelf to a product
    /// </summary>
    /// <param name="productId"></param>
    internal void SetProductId(long productId)
    {
        //if (this.ProductId.HasValue && this.ProductId == productId)
        //    throw new ArgumentException("ProductId");

        if (productId <= 0)
        {
            throw new DomainValidationException($"{nameof(productId)} must be greater than zero.");
        }

        ProductId = productId;
    }
}
