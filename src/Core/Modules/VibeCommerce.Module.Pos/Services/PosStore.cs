using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using VibeCommerce.Module.Core.Data;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>
/// Database plumbing of the cash register sale: one transaction around the checkout, the order, its stock, payment and
/// status, and forgetting what a rolled-back attempt left in the change tracker.
/// </summary>
public interface IPosStore
{
    /// <summary>A new transaction; disposing it without <see cref="IPosTransaction.Commit"/> rolls everything back.</summary>
    Task<IPosTransaction> BeginTransaction();

    /// <summary>
    /// Inside the open transaction, waits until no other request is selling under the same app sale id at the register
    /// (PostgreSQL advisory lock, released with the transaction), so a resend racing the original finds its order.
    /// </summary>
    Task LockSale(long registerId, Guid clientSaleId);

    /// <summary>
    /// Inside the open transaction, waits until no other request is changing the restaurant tab (sending, voiding, paying,
    /// moving), so its quantities are checked and changed one request at a time.
    /// </summary>
    Task LockTab(long tabId);

    /// <summary>Stops tracking every entity (after a rollback, so nothing of it is saved later in the request).</summary>
    void ForgetChanges();
}

public interface IPosTransaction : IAsyncDisposable
{
    Task Commit();
}

public class PosStore(VibeDbContext db) : IPosStore
{
    private readonly VibeDbContext _db = db;

    public async Task<IPosTransaction> BeginTransaction()
    {
        if (!_db.Database.IsRelational())
        {
            return new NoTransaction();
        }

        if (_db.Database.CurrentTransaction != null)
        {
            throw new InvalidOperationException("A cash register sale runs in its own transaction.");
        }

        return new OwnTransaction(await _db.Database.BeginTransactionAsync());
    }

    public async Task LockSale(long registerId, Guid clientSaleId)
    {
        if (!_db.Database.IsRelational())
        {
            return;
        }

        // Two 32-bit keys: the register and a hash of the sale id. A collision only makes two sales wait for each other.
        var registerKey = unchecked((int)registerId);
        var saleKey = clientSaleId.GetHashCode();
        await _db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({registerKey}, {saleKey})");
    }

    public async Task LockTab(long tabId)
    {
        if (!_db.Database.IsRelational())
        {
            return;
        }

        // Key space of its own (first key) so it never waits on a sale lock.
        await _db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({TabLockSpace}, {unchecked((int)tabId)})");
    }

    /// <summary>First key of tab locks (sale locks use the register id there).</summary>
    public const int TabLockSpace = -7001;

    public void ForgetChanges() => _db.ChangeTracker.Clear();

    private sealed class OwnTransaction(IDbContextTransaction transaction) : IPosTransaction
    {
        public Task Commit() => transaction.CommitAsync();

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }

    private sealed class NoTransaction : IPosTransaction
    {
        public Task Commit() => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
