using System;

namespace PSW.Domain
{
    /// <summary>Version 1. Value copies advance independently. Never shared with UI or AI.</summary>
    public struct BattleRandom
    {
        private uint _state;

        private BattleRandom(uint seed, uint stream, uint attempt = 0)
        {
            uint hash = Mix(2166136261u, seed);
            hash = Mix(hash, stream);
            hash = Mix(hash, attempt);
            _state = hash == 0 ? 1u : hash;
        }

        public static Team Initiative(uint seed)
        {
            BattleRandom random = new BattleRandom(seed, 1);
            return (Team)random.NextInt(2);
        }

        public static BattleRandom Combat(uint seed)
        {
            return new BattleRandom(seed, 2);
        }

        internal static BattleRandom Map(uint seed, uint attempt)
        {
            return new BattleRandom(seed, 3, attempt);
        }

        public int NextInt(int exclusiveMax)
        {
            if (exclusiveMax <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(exclusiveMax));
            }

            if (_state == 0)
            {
                throw new InvalidOperationException("The random stream must be initialized.");
            }

            // xorshift32 cycles through 1..uint.MaxValue. Reject the incomplete final bucket.
            uint bound = (uint)exclusiveMax;
            uint limit = uint.MaxValue - uint.MaxValue % bound;
            uint sample;
            do
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
                sample = _state - 1;
            }
            while (sample >= limit);

            return (int)(sample % bound);
        }

        private static uint Mix(uint hash, uint word)
        {
            for (int i = 0; i < 4; i++)
            {
                hash = unchecked((hash ^ (word & 255u)) * 16777619u);
                word >>= 8;
            }

            return hash;
        }
    }
}
