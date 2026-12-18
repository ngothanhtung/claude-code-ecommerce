using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Data;

public class RepositoryWithTypedId<T, TId> : IRepositoryWithTypedId<T, TId> where T : class, IEntityWithTypedId<TId>
{
    public RepositoryWithTypedId(VibeDbContext context)
    {
        Context = context;
        DbSet = Context.Set<T>();
    }

    protected DbContext Context { get; }

    protected DbSet<T> DbSet { get; }

    public void Add(T entity)
    {
        DbSet.Add(entity);
    }

    public void AddRange(IEnumerable<T> entity)
    {
        DbSet.AddRange(entity);
    }

    /// <summary>
    /// Starts a transaction, or joins the one the caller already runs (e.g. a cash register sale wrapping the order, its
    /// payment and its status): then commit and rollback of the returned transaction do nothing and the caller's decide.
    /// </summary>
    public IDbContextTransaction BeginTransaction()
    {
        if (Context.Database.CurrentTransaction != null)
        {
            return new JoinedTransaction(Context.Database.CurrentTransaction.TransactionId);
        }

        return Context.Database.BeginTransaction();
    }

    private sealed class JoinedTransaction(System.Guid transactionId) : IDbContextTransaction
    {
        public System.Guid TransactionId { get; } = transactionId;

        public void Commit() { }

        public Task CommitAsync(System.Threading.CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Rollback() { }

        public Task RollbackAsync(System.Threading.CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Dispose() { }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    public void SaveChanges()
    {
        Context.SaveChanges();
    }

    public Task SaveChangesAsync()
    {
        return Context.SaveChangesAsync();
    }

    public IQueryable<T> Query()
    {
        return DbSet;
    }

    public void Remove(T entity)
    {
        DbSet.Remove(entity);
    }
}
