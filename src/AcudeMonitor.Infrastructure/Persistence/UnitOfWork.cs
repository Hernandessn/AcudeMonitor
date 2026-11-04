
using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace AcudeMonitor.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _dbContext;

    public UnitOfWork(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (IsDuplicateKeyException(ex))
        {
            _dbContext.ChangeTracker.Clear();

            throw new DuplicateKeyException(
                "A record with a duplicate unique key already exists.",
                ex);
        }
    }

    private static bool IsDuplicateKeyException(
        DbUpdateException exception)
    {
        return exception.InnerException is MySqlException mysqlException
            && mysqlException.Number == 1062;
    }
}
