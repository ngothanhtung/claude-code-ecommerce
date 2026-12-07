using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Data;

namespace VibeCommerce.Module.Inventory.Services;

/// <summary>Database plumbing of the inventory service: the transaction and the row locks that serialise stock changes
/// of the same product (so two orders cannot take the same last unit).</summary>
public interface IInventoryStore
{
    /// <summary>Starts a transaction, or joins the one already running (e.g. the order being placed).</summary>
    Task<IInventoryTransaction> BeginTransaction();

    /// <summary>Locks the product rows until the transaction ends (always in id order, so two callers cannot deadlock).</summary>
    Task LockProducts(IReadOnlyCollection<long> productIds);

    /// <summary>Forgets unsaved changes of the entities (a failed batch must not be saved by a later SaveChanges).</summary>
    void Discard(IEnumerable<object> entities);
}

public interface IInventoryTransaction : IAsyncDisposable
{
    Task Commit();
}

public class InventoryStore(VibeDbContext db) : IInventoryStore
{
    private readonly VibeDbContext _db = db;

    public async Task<IInventoryTransaction> BeginTransaction()
    {
        if (!_db.Database.IsRelational() || _db.Database.CurrentTransaction != null)
        {
            return JoinedTransaction.Instance;
        }

        return new OwnTransaction(await _db.Database.BeginTransactionAsync());
    }

    public async Task LockProducts(IReadOnlyCollection<long> productIds)
    {
        if (productIds.Count == 0 || !_db.Database.IsRelational())
        {
            return;
        }

        var table = _db.Model.FindEntityType(typeof(Product))!.GetTableName();
        var ids = productIds.Distinct().OrderBy(x => x).ToArray();
        await _db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM \"{table}\" WHERE \"Id\" = ANY({{0}}) ORDER BY \"Id\" FOR UPDATE", ids);
    }

    public void Discard(IEnumerable<object> entities)
    {
        foreach (var entity in entities)
        {
            var entry = _db.Entry(entity);
            if (entry.State == EntityState.Added)
            {
                entry.State = EntityState.Detached;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.CurrentValues.SetValues(entry.OriginalValues);
                entry.State = EntityState.Unchanged;
            }
        }
    }

    private sealed class JoinedTransaction : IInventoryTransaction
    {
        public static readonly JoinedTransaction Instance = new();

        public Task Commit() => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class OwnTransaction(IDbContextTransaction transaction) : IInventoryTransaction
    {
        public Task Commit() => transaction.CommitAsync();

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
