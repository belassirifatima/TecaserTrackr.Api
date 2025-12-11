using TecaserTrackr.Api.Data;

namespace TecaserTrackr.Api.Interfaces;

public interface IUnitOfWork : IDisposable
{
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
    ApplicationDbContext GetDbContext();
}