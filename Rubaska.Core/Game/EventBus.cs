using System;
using System.Collections.Generic;

namespace Rubaska.Core;

/// <summary>
/// Static typed event bus: producers call <see cref="Raise{TEvent}"/> from anywhere,
/// consumers <see cref="Subscribe{TEvent}"/>; events are queued and dispatched once
/// per frame by <see cref="Flush"/> (called at the end of <c>RubaskaGame.Update</c>),
/// decoupling the moment an event happens from its handling. Events raised while
/// <see cref="Flush"/> is running are deferred to the next frame. Events with no
/// subscribers are dropped on raise. Not thread-safe — game thread only.
/// </summary>
static class EventBus
{
    private readonly struct HandlerEntry
    {
        public readonly Delegate Original;
        public readonly Action<object> Invoke;

        public HandlerEntry(Delegate original, Action<object> invoke)
        {
            Original = original;
            Invoke = invoke;
        }
    }

    private static readonly Dictionary<Type, List<HandlerEntry>> Handlers = new Dictionary<Type, List<HandlerEntry>>();

    private static Queue<(Type Type, object Payload)> _pending = new Queue<(Type, object)>();
    private static Queue<(Type Type, object Payload)> _dispatch = new Queue<(Type, object)>();
    private static bool _isFlushing;

    /// <summary>Queues an event for dispatch at the end of the current frame.</summary>
    public static void Raise<TEvent>(TEvent evt)
    {
        if (!Handlers.ContainsKey(typeof(TEvent)))
            return;

        _pending.Enqueue((typeof(TEvent), evt));
    }

    public static void Subscribe<TEvent>(Action<TEvent> handler)
    {
        if (!Handlers.TryGetValue(typeof(TEvent), out List<HandlerEntry> entries))
        {
            entries = new List<HandlerEntry>();
            Handlers.Add(typeof(TEvent), entries);
        }

        entries.Add(new HandlerEntry(handler, payload => handler((TEvent)payload)));
    }

    public static bool Unsubscribe<TEvent>(Action<TEvent> handler)
    {
        if (!Handlers.TryGetValue(typeof(TEvent), out List<HandlerEntry> entries))
            return false;

        for (int i = 0; i < entries.Count; i++)
        {
            if (!entries[i].Original.Equals(handler))
                continue;

            entries.RemoveAt(i);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Dispatches all queued events in FIFO order, then empties the queue.
    /// Events raised by handlers during this pass land in the next frame's queue.
    /// </summary>
    public static void Flush()
    {
        if (_isFlushing)
            return;

        if (_pending.Count == 0)
            return;

        (_pending, _dispatch) = (_dispatch, _pending);
        _isFlushing = true;

        try
        {
            while (_dispatch.Count > 0)
            {
                (Type type, object payload) = _dispatch.Dequeue();

                if (!Handlers.TryGetValue(type, out List<HandlerEntry> entries) || entries.Count == 0)
                    continue;

                if (entries.Count == 1)
                {
                    entries[0].Invoke(payload);
                    continue;
                }

                HandlerEntry[] snapshot = entries.ToArray();
                foreach (HandlerEntry entry in snapshot)
                    entry.Invoke(payload);
            }
        }
        finally
        {
            _isFlushing = false;
        }
    }

    /// <summary>Drops queued events and removes every subscription (e.g. between runs).</summary>
    public static void Reset()
    {
        _pending.Clear();
        _dispatch.Clear();
        Handlers.Clear();
    }
}
