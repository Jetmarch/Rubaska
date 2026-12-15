using System;
using System.Collections.Generic;
using Rubaska.Core.Config;

namespace Rubaska.Core;

/// <summary>
/// A single batch requested by a <see cref="SpawnTimeline"/>; the owner
/// (ArenaScene) decides where to place the enemies.
/// </summary>
class SpawnRequest
{
    public string EnemyType { get; }
    public int Count { get; }
    public float? RingRadius { get; }
    public EnemyStatMultipliers StatMultipliers { get; }

    public SpawnRequest(string enemyType, int count, float? ringRadius, EnemyStatMultipliers statMultipliers = null)
    {
        EnemyType = enemyType;
        Count = count;
        RingRadius = ringRadius;
        StatMultipliers = statMultipliers;
    }
}

/// <summary>
/// Drives mission enemy spawning from a <see cref="SpawnTimelineConfig"/>:
/// each active phase spawns a batch every interval, one-shot events fire at
/// their scheduled time. Batches are announced as <see cref="SpawnRequest"/>
/// events on the <see cref="EventBus"/>; placement and pooling stay with the
/// owner. Rebuilding via <see cref="Configure"/> keeps
/// the elapsed time, so config reloads mid-run only re-schedule the future.
/// </summary>
class SpawnTimeline
{
    /// <summary>Runtime state of one validated phase, kept in config order.</summary>
    public struct PhaseRuntime
    {
        public SpawnPhaseConfig Config;
        public float NextFire;
    }

    private readonly List<PhaseRuntime> _phases = new List<PhaseRuntime>();
    private List<SpawnEventConfig> _events = new List<SpawnEventConfig>();
    private int _nextEventIndex;

    /// <summary>Mission time in seconds.</summary>
    public float ElapsedTime { get; private set; }

    public bool HasSchedule => _phases.Count > 0 || _events.Count > 0;

    /// <summary>Validated phases in config order; exposed for debug visualization.</summary>
    public IReadOnlyList<PhaseRuntime> Phases => _phases;

    /// <summary>Validated events sorted by time; exposed for debug visualization.</summary>
    public IReadOnlyList<SpawnEventConfig> Events => _events;

    /// <summary>
    /// (Re)builds runtime state from the config, preserving <see cref="ElapsedTime"/>:
    /// phases that already ended never fire again, phases in progress fire on their
    /// next tick, events whose time passed are not replayed. Invalid entries are
    /// skipped with a console message.
    /// </summary>
    public void Configure(SpawnTimelineConfig config)
    {
        _phases.Clear();

        if (config?.Phases != null)
        {
            foreach (SpawnPhaseConfig phase in config.Phases)
            {
                if (phase.Interval <= 0f || phase.From > phase.To)
                {
                    Console.WriteLine(
                        $"Skipping invalid spawn phase '{phase.EnemyType}' (from {phase.From}, to {phase.To}, interval {phase.Interval}).");
                    continue;
                }

                _phases.Add(new PhaseRuntime
                {
                    Config = phase,
                    NextFire = ElapsedTime < phase.From ? phase.From : ElapsedTime,
                });
            }
        }

        _events = new List<SpawnEventConfig>();
        if (config?.Events != null)
        {
            foreach (SpawnEventConfig spawnEvent in config.Events)
            {
                if (spawnEvent.Count <= 0)
                {
                    Console.WriteLine($"Skipping spawn event '{spawnEvent.EnemyType}' with non-positive count.");
                    continue;
                }

                _events.Add(spawnEvent);
            }

            _events.Sort((a, b) => a.Time.CompareTo(b.Time));
        }

        _nextEventIndex = _events.FindIndex(e => e.Time > ElapsedTime);
        if (_nextEventIndex < 0)
            _nextEventIndex = _events.Count;
    }

    public void Update(float deltaTime)
    {
        if (!HasSchedule)
            return;

        ElapsedTime += deltaTime;

        for (int i = 0; i < _phases.Count; i++)
        {
            PhaseRuntime phase = _phases[i];
            if (phase.NextFire > ElapsedTime || ElapsedTime > phase.Config.To)
                continue;

            // Snap to now after a long frame so a paused/breakpointed game
            // does not dump the missed batches all at once.
            phase.NextFire = MathF.Max(phase.NextFire + phase.Config.Interval, ElapsedTime);
            _phases[i] = phase;

            EventBus.Raise(new SpawnRequest(phase.Config.EnemyType, phase.Config.BatchSize, phase.Config.RingRadius, phase.Config.StatMultipliers));
        }

        while (_nextEventIndex < _events.Count && _events[_nextEventIndex].Time <= ElapsedTime)
        {
            SpawnEventConfig spawnEvent = _events[_nextEventIndex];
            _nextEventIndex++;

            EventBus.Raise(new SpawnRequest(spawnEvent.EnemyType, spawnEvent.Count, spawnEvent.RingRadius, spawnEvent.StatMultipliers));
        }
    }
}
