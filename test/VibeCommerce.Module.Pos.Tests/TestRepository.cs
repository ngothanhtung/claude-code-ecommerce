using System.Collections.Generic;
using System.Linq;
using MockQueryable.Moq;
using Moq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Pos.Tests;

/// <summary>An in-memory <see cref="IRepository{T}"/> over a list (ids assigned on add).</summary>
public sealed class TestRepository<T> where T : class, IEntityWithTypedId<long>
{
    private static long _nextId = 1000;

    public List<T> Rows { get; } = [];

    public Mock<IRepository<T>> Mock { get; } = new();

    public IRepository<T> Object => Mock.Object;

    public TestRepository()
    {
        Mock.Setup(x => x.Query()).Returns(() => Rows.BuildMock());
        Mock.Setup(x => x.Add(It.IsAny<T>())).Callback<T>(x => Add(x));
        Mock.Setup(x => x.Remove(It.IsAny<T>())).Callback<T>(x => Rows.Remove(x));
    }

    public T Add(T entity)
    {
        if (entity.Id == 0)
        {
            SetId(entity, System.Threading.Interlocked.Increment(ref _nextId));
        }

        Rows.Add(entity);
        return entity;
    }

    public static TEntity WithId<TEntity>(TEntity entity, long id) where TEntity : IEntityWithTypedId<long>
    {
        SetId(entity, id);
        return entity;
    }

    private static void SetId(object entity, long id)
    {
        var type = entity is EntityBase ? typeof(EntityBaseWithTypedId<long>) : entity.GetType();
        type.GetProperty(nameof(EntityBase.Id))!.SetValue(entity, id);
    }
}
