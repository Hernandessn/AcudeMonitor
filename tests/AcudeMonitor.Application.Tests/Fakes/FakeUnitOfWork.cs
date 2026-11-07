using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Exceptions;

namespace AcudeMonitor.Application.Tests.Fakes;

public class FakeUnitOfWork : IUnitOfWork
{
    public bool SaveChangesWasCalled { get; private set; }
    public int SaveChangesCallCount { get; private set; }
    public int ConflictsToThrow { get; set; }
    public Exception? ExceptionToThrow { get; set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveChangesCallCount++;

        if (ExceptionToThrow is not null)
            throw ExceptionToThrow;

        if (ConflictsToThrow > 0)
        {
            ConflictsToThrow--;
            throw new DuplicateKeyException("Simulated duplicate key.");
        }

        SaveChangesWasCalled = true;
        return Task.CompletedTask;
    }
}