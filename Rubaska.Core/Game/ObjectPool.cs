using System;
using System.Collections.Generic;

namespace Rubaska.Core;

/// <summary>
/// Stack-based pool for frequently spawned runtime objects (enemies,
/// projectiles, damage zones). <see cref="Get"/> returns a pooled instance or
/// creates a new one via the factory; <see cref="Return"/> puts an instance
/// back for reuse. The pool does not reset objects — callers initialize an
/// instance right after taking it (e.g. via a Reset method).
/// Not thread-safe: intended for single-threaded use from the game loop.
/// </summary>
class ObjectPool<T> where T : class
{
    private readonly Stack<T> available;
    private readonly Func<T> factory;

    /// <summary>How many instances are currently sitting in the pool.</summary>
    public int AvailableCount => available.Count;

    /// <summary>Total instances ever created by the factory.</summary>
    public int TotalCreated { get; private set; }

    public ObjectPool(Func<T> factory, int prewarmCount = 0)
    {
        this.factory = factory ?? throw new ArgumentNullException(nameof(factory));

        available = new Stack<T>(Math.Max(prewarmCount, 1));
        for (int i = 0; i < prewarmCount; i++)
            available.Push(CreateNew());
    }

    public T Get()
    {
        return available.Count > 0 ? available.Pop() : CreateNew();
    }

    public void Return(T item)
    {
        available.Push(item);
    }

    private T CreateNew()
    {
        TotalCreated++;
        return factory();
    }
}
