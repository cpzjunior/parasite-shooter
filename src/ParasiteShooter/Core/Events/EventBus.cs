using System;
using System.Collections.Generic;

namespace ParasiteShooter.Core.Events;

/// <summary>
/// Minimal synchronous publish/subscribe. Publishers (the simulation) don't know who listens
/// (audio, effects, HUD...), which keeps systems decoupled: adding a new reaction to a
/// "cell infected" never requires touching the simulation.
/// </summary>
public interface IEventBus
{
    /// <summary>Notifies every subscriber of <typeparamref name="TEvent"/>, immediately and in order.</summary>
    /// <typeparam name="TEvent">Type of the event; subscribers are matched by this exact type.</typeparam>
    /// <param name="gameEvent">The event data.</param>
    void Publish<TEvent>(TEvent gameEvent);

    /// <summary>Starts listening to an event type.</summary>
    /// <typeparam name="TEvent">Type of the event to listen to.</typeparam>
    /// <param name="handler">Called for every published event.</param>
    /// <returns>Dispose it to stop listening (for example when a scene closes).</returns>
    IDisposable Subscribe<TEvent>(Action<TEvent> handler);
}

/// <summary>Default <see cref="IEventBus"/> implementation, based on a dictionary of handler lists.</summary>
public sealed class EventBus : IEventBus
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();

    /// <inheritdoc />
    public void Publish<TEvent>(TEvent gameEvent)
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out var handlers) || handlers.Count == 0)
        {
            return;
        }

        // Copy so handlers may subscribe/unsubscribe while being notified.
        foreach (var handler in handlers.ToArray())
        {
            ((Action<TEvent>)handler)(gameEvent);
        }
    }

    /// <inheritdoc />
    public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out var handlers))
        {
            handlers = new List<Delegate>();
            _handlers[typeof(TEvent)] = handlers;
        }

        handlers.Add(handler);
        return new Subscription(() => handlers.Remove(handler));
    }

    /// <summary>Removes a handler once, no matter how many times it is disposed.</summary>
    private sealed class Subscription : IDisposable
    {
        private Action? _unsubscribe;

        /// <summary>Remembers how to remove the handler.</summary>
        public Subscription(Action unsubscribe)
        {
            _unsubscribe = unsubscribe;
        }

        /// <summary>Removes the handler.</summary>
        public void Dispose()
        {
            _unsubscribe?.Invoke();
            _unsubscribe = null;
        }
    }
}
