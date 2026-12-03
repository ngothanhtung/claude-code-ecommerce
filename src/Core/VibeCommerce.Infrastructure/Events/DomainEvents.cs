using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace VibeCommerce.Infrastructure.Events;

/// <summary>Something that happened in the domain (order created, user signed in…), published in-process.</summary>
public interface IDomainEvent;

/// <summary>
/// Reacts to a domain event. Register each handler explicitly in its module's ModuleInitializer:
/// <c>services.AddTransient&lt;IDomainEventHandler&lt;OrderCreated&gt;, MyHandler&gt;()</c>.
/// </summary>
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}

/// <summary>Publishes domain events to their handlers.</summary>
public interface IDomainEventPublisher
{
    /// <summary>
    /// Runs every handler of <typeparamref name="TEvent"/> one after the other, in the caller's DI scope (so they
    /// share its DbContext and transaction). An exception stops the remaining handlers and reaches the caller.
    /// </summary>
    Task Publish<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default) where TEvent : IDomainEvent;
}

public sealed class DomainEventPublisher(IServiceProvider serviceProvider) : IDomainEventPublisher
{
    public async Task Publish<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default) where TEvent : IDomainEvent
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        foreach (var handler in serviceProvider.GetServices<IDomainEventHandler<TEvent>>())
        {
            await handler.Handle(domainEvent, cancellationToken);
        }
    }
}
