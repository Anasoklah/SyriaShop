namespace SyriaShop.Application;

public interface IUnitOfWork
{
    // Must be held in a transaction before reading or creating the customer cart.
    Task AcquireCartLockAsync(Guid customerId, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
