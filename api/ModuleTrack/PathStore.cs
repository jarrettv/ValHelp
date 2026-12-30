using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;

namespace ValHelpApi.ModuleTrack;

/// <summary>
/// In-memory store of player paths during live events.
/// Fed by TrackLogTracker when Path= codes arrive.
/// SSE connections subscribe for real-time updates.
/// </summary>
public class PathStore
{
    private readonly ConcurrentDictionary<string, SeedState> _seeds = new();

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    // ── Data structures ──

    public record PathPoint(int T, int X, int Z, bool J = false);

    public record StatePoint(int T, PlayerStateSnapshot State);

    // Client-reported score at a point on the event timeline (T = seconds since
    // event start). One per track-log batch — the authoritative running score,
    // so the map can scrub score history instead of re-deriving it from logs.
    public record ScorePoint(int T, int Score);

    public record PathEvent(string Type, string PlayerId, object Data);

    private class SeedState
    {
        public readonly ConcurrentDictionary<string, PlayerPath> Players = new();
        public readonly List<ChannelWriter<PathEvent>> Subscribers = new();
        public readonly Lock SubLock = new();
    }

    private class PlayerPath
    {
        public readonly List<PathPoint> Points = new();
        public readonly List<StatePoint> States = new();
        public readonly List<ScorePoint> Scores = new();
        public readonly Lock PointsLock = new();
    }

    // ── Called by TrackLogTracker ──

    public void AddPathPoints(string seed, string playerId, PathPoint[] points)
    {
        var state = _seeds.GetOrAdd(seed, _ => new SeedState());
        var player = state.Players.GetOrAdd(playerId, _ => new PlayerPath());

        lock (player.PointsLock)
        {
            player.Points.AddRange(points);
        }

        Broadcast(state, new PathEvent("path", playerId, points));
    }

    public void AddStatePoints(string seed, string playerId, StatePoint[] states)
    {
        var state = _seeds.GetOrAdd(seed, _ => new SeedState());
        var player = state.Players.GetOrAdd(playerId, _ => new PlayerPath());

        lock (player.PointsLock)
        {
            player.States.AddRange(states);
        }

        Broadcast(state, new PathEvent("state", playerId, states));
    }

    public void AddScorePoints(string seed, string playerId, ScorePoint[] scores)
    {
        var state = _seeds.GetOrAdd(seed, _ => new SeedState());
        var player = state.Players.GetOrAdd(playerId, _ => new PlayerPath());

        lock (player.PointsLock)
        {
            player.Scores.AddRange(scores);
        }

        Broadcast(state, new PathEvent("score", playerId, scores));
    }

    // ── Called by SSE endpoint ──

    /// <summary>
    /// Subscribe to path updates for a seed. Returns current state + a channel reader for live updates.
    /// </summary>
    public (Dictionary<string, PathPoint[]> paths, Dictionary<string, StatePoint[]> states, Dictionary<string, ScorePoint[]> scores, int viewers, ChannelReader<PathEvent> reader, ChannelWriter<PathEvent> writer) Subscribe(string seed)
    {
        var state = _seeds.GetOrAdd(seed, _ => new SeedState());
        var channel = Channel.CreateBounded<PathEvent>(new BoundedChannelOptions(256)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });

        int viewers;
        lock (state.SubLock)
        {
            state.Subscribers.Add(channel.Writer);
            viewers = state.Subscribers.Count;
        }

        // Snapshot current paths, states and scores
        var snapshot = new Dictionary<string, PathPoint[]>();
        var statesSnapshot = new Dictionary<string, StatePoint[]>();
        var scoresSnapshot = new Dictionary<string, ScorePoint[]>();
        foreach (var (id, player) in state.Players)
        {
            lock (player.PointsLock)
            {
                snapshot[id] = player.Points.ToArray();
                if (player.States.Count > 0)
                    statesSnapshot[id] = player.States.ToArray();
                if (player.Scores.Count > 0)
                    scoresSnapshot[id] = player.Scores.ToArray();
            }
        }

        // Notify everyone else of the updated viewer count
        BroadcastViewers(state, viewers);

        return (snapshot, statesSnapshot, scoresSnapshot, viewers, channel.Reader, channel.Writer);
    }

    /// <summary>Remove a specific subscriber and notify remaining viewers of the new count.</summary>
    public void Unsubscribe(string seed, ChannelWriter<PathEvent> writer)
    {
        if (!_seeds.TryGetValue(seed, out var state)) return;

        int viewers;
        lock (state.SubLock)
        {
            state.Subscribers.Remove(writer);
            viewers = state.Subscribers.Count;
        }
        writer.TryComplete();
        BroadcastViewers(state, viewers);
    }

    private static void BroadcastViewers(SeedState state, int count)
    {
        var evt = new PathEvent("viewers", "", count);
        lock (state.SubLock)
        {
            for (int i = state.Subscribers.Count - 1; i >= 0; i--)
            {
                if (!state.Subscribers[i].TryWrite(evt))
                {
                    state.Subscribers[i].TryComplete();
                    state.Subscribers.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>Passes something on to whoever is watching, without keeping it. For events with their own storage.</summary>
    public void Publish(string key, PathEvent evt)
    {
        if (_seeds.TryGetValue(key, out var state)) Broadcast(state, evt);
    }

    // ── Internal ──

    private static void Broadcast(SeedState state, PathEvent evt)
    {
        lock (state.SubLock)
        {
            for (int i = state.Subscribers.Count - 1; i >= 0; i--)
            {
                if (!state.Subscribers[i].TryWrite(evt))
                {
                    // Channel full or completed — remove dead subscriber
                    state.Subscribers[i].TryComplete();
                    state.Subscribers.RemoveAt(i);
                }
            }
        }
    }

    // ── Backfill from DB (called on SSE connect if PathStore is empty for this seed) ──

    public void BackfillPaths(string seed, string playerId, PathPoint[] points, StatePoint[]? states = null, ScorePoint[]? scores = null)
    {
        var state = _seeds.GetOrAdd(seed, _ => new SeedState());
        var player = state.Players.GetOrAdd(playerId, _ => new PlayerPath());

        lock (player.PointsLock)
        {
            player.Points.AddRange(points);
            if (states is { Length: > 0 })
                player.States.AddRange(states);
            if (scores is { Length: > 0 })
                player.Scores.AddRange(scores);
        }
    }

    public bool HasData(string seed)
    {
        return _seeds.TryGetValue(seed, out var state) && !state.Players.IsEmpty;
    }
}
