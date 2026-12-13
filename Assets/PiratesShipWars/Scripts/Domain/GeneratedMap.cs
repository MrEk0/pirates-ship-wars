using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class GeneratedMap
    {
        internal GeneratedMap(uint seed, BattleConfig rules, List<MapIssue> failures, bool fallback)
        {
            Seed = seed;
            Config = rules;
            Rejections = failures.AsReadOnly();
            UsedFallback = fallback;
        }

        public uint Seed { get; }
        public int Version => MapGenerator.Version;
        public BattleConfig Config { get; }
        public bool UsedFallback { get; }
        public IReadOnlyList<MapIssue> Rejections { get; }
    }
}
