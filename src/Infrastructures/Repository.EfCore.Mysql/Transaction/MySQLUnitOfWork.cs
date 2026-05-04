using Microsoft.Extensions.Logging;

namespace Adnc.Infra.Repository.EfCore.MySql.Transaction;

public class MySqlUnitOfWork<TDbContext>(TDbContext context, ILogger<MySqlUnitOfWork<TDbContext>>? logger, ICapPublisher? publisher = null) : UnitOfWork<TDbContext>(context, logger)
    where TDbContext : DbContext
{
    private readonly TDbContext _context = context;
    private readonly ICapPublisher? _publisher = publisher;
    //private readonly ILogger<MySqlUnitOfWork<TDbContext>>? _logger = logger;

    protected override IDbContextTransaction GetDbContextTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
    {
        if (distributed)
        {
            if (_publisher is null)
            {
                throw new ArgumentException("CapPublisher is null");
            }
            else
            {
                return _context.Database.BeginTransaction(isolationLevel, _publisher, false);
            }
        }
        else
        {
            return _context.Database.BeginTransaction(isolationLevel);
        }
    }
}
