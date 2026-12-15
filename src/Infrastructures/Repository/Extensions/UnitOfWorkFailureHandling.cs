namespace Adnc.Infra.Repository;

public static class UnitOfWorkFailureHandling
{
    public static Exception RollbackAfterFailure(this IUnitOfWork unitOfWork, Exception exception)
    {
        try
        {
            unitOfWork.Rollback();
            return exception;
        }
        catch (Exception rollbackException)
        {
            return new AggregateException(exception, rollbackException);
        }
    }

    public static async Task<Exception> RollbackAfterFailureAsync(this IUnitOfWork unitOfWork, Exception exception)
    {
        try
        {
            await unitOfWork.RollbackAsync();
            return exception;
        }
        catch (Exception rollbackException)
        {
            return new AggregateException(exception, rollbackException);
        }
    }
}
