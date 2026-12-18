using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SyriaShop.Application.Exceptions;
using SyriaShop.Application;

namespace SyriaShop.Infrastructure;

public sealed class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("The order or product changed concurrently. Reload and try again.");
        }
    }

    public async Task AcquireCartLockAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("A cart lock requires an active transaction.");
        }

        var resource = $"cart:{customerId:D}";
        try
        {
            // Transaction-owned database lock also serializes creation of a previously absent cart.
            await context.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource={resource},
                    @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
                IF @result < 0 THROW 51001, 'The cart is busy. Retry the operation.', 1;
                """, cancellationToken);
        }
        catch (SqlException ex) when (ex.Number == 51001)
        {
            throw new ConflictException("The cart is busy. Retry the operation.");
        }
    }

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        return new UnitOfWorkTransaction(transaction);
    }
}
