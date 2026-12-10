using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace AstralDeep.Data
{
    /// <summary>A joint on a station part, in the part's own space (Unity axes, metres).</summary>
    public sealed class StationSocket
    {
        public string Name { get; set; }
        public float[] Pos { get; set; }
        public float[] Normal { get; set; }
    }

    /// <summary>A named point on a part where ships dock or line up to, in the part's own space.</summary>
    public sealed class StationAnchor
    {
        /// <summary>PAD_S, PAD_M, BAY_L or APPROACH.</summary>
        public string Type { get; set; }
        public float[] Pos { get; set; }
        public float[] Normal { get; set; }
    }

    public sealed class StationPart
    {
        /// <summary>Model file name; the Addressables address is built from it.</summary>
        public string Mesh { get; set; }
        /// <summary>The box around the model: size and centre in the part's own space.</summary>
        public float[] Size { get; set; }
        public float[] Center { get; set; }
        public List<StationSocket> Sockets { get; set; } = new List<StationSocket>();
        public List<StationAnchor> Anchors { get; set; } = new List<StationAnchor>();

        public StationSocket Socket(string name) => Sockets.FirstOrDefault(socket => socket.Name == name)
            ?? throw new InvalidOperationException($"{Mesh} has no socket '{name}'.");
    }

    /// <summary>One part of a station: which socket of which earlier node it hangs on. The first node is the root.</summary>
    public sealed class StationNode
    {
        public string Id { get; set; }
        public string Part { get; set; }
        public string Parent { get; set; }
        public string ParentSocket { get; set; }
        public string Socket { get; set; }
        public float Roll { get; set; }
    }

    public sealed class StationSettings
    {
        public string Theme { get; set; }
        public string Tier { get; set; }
    }

    public sealed class StationLayout
    {
        /// <summary>Only presets have one.</summary>
        public string Id { get; set; }
        public string Name { get; set; }
        public StationSettings Settings { get; set; }
        public List<StationNode> Nodes { get; set; } = new List<StationNode>();
    }

    /// <summary>The station library StationForge exports (Data/StationPool.json). Read only.</summary>
    public sealed class StationPool
    {
        public const string Address = "Data/StationPool.json";

        public Dictionary<string, StationPart> Parts { get; set; }
        public List<StationLayout> Presets { get; set; }

        private Dictionary<string, List<StationLayout>> _presetsByTier;

        public static StationPool Parse(string json)
        {
            var pool = JsonConvert.DeserializeObject<StationPool>(json);
            if (pool?.Parts == null || pool.Presets == null || pool.Presets.Count == 0)
                throw new FormatException("The station pool has no parts or no presets.");
            if (pool.Presets.Any(preset => string.IsNullOrWhiteSpace(preset?.Settings?.Tier)))
                throw new FormatException("A station preset has no size tier.");
            pool._presetsByTier = pool.Presets.GroupBy(preset => preset.Settings.Tier)
                .ToDictionary(group => group.Key, group => group.ToList());
            return pool;
        }

        /// <summary>The presets of one size, in file order.</summary>
        public IReadOnlyList<StationLayout> PresetsForTier(string tier) => _presetsByTier.TryGetValue(tier, out List<StationLayout> presets)
            ? presets
            : throw new InvalidOperationException($"The station pool has no presets for tier {tier}.");
    }
}
