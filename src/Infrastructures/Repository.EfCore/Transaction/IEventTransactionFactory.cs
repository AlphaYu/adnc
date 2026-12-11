using System.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace Adnc.Infra.Repository.EfCore.Transaction;

/// <summary>Starts a database transaction coordinated with event publishing for the specified unit of work.</summary>
public interface IEventTransactionFactory<TUnitOfWork>
{
    IDbContextTransaction BeginTransaction(AdncDbContext context, IsolationLevel isolationLevel);
}
