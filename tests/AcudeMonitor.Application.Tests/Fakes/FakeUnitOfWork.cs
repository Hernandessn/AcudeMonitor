using AcudeMonitor.Application.Abstractions;
namespace AcudeMonitor.Application.Tests.Fakes
{
    public class FakeUnitOfWork : IUnitOfWork
    {
        public bool SaveChangesWasCalled { get; private set; }
        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesWasCalled = true;
            return Task.CompletedTask;
        }
    }
}
