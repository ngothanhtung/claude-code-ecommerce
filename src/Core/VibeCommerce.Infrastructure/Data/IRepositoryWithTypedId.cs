using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Infrastructure.Data;

public interface IRepositoryWithTypedId<T, TId> where T : IEntityWithTypedId<TId>
{
    IQueryable<T> Query();

    void Add(T entity);

    void AddRange(IEnumerable<T> entity);

    /// <summary>Starts a transaction, or joins the caller's (whose commit / rollback then decide).</summary>
    IDbContextTransaction BeginTransaction();

    void SaveChanges();

    Task SaveChangesAsync();

    void Remove(T entity);
}
