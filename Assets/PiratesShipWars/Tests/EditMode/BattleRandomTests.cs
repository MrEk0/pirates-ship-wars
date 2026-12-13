using System;
using NUnit.Framework;
using PSW.Domain;

namespace PSW.Tests.EditMode
{
    public sealed class BattleRandomTests
    {
        [TestCase(0u, Team.B, 42, 41, 21)]
        [TestCase(42u, Team.A, 83, 61, 11)]
        [TestCase(uint.MaxValue, Team.B, 56, 63, 14)]
        public void RandomV1_PreservesReferenceSequenceAndIndependentStreams(uint seed, Team first,
            int one, int two, int three)
        {
            BattleRandom combat = BattleRandom.Combat(seed);
            Assert.That(combat.NextInt(100), Is.EqualTo(one));
            Assert.That(BattleRandom.Initiative(seed), Is.EqualTo(first));
            Assert.That(combat.NextInt(100), Is.EqualTo(two));
            Assert.That(BattleRandom.Initiative(seed), Is.EqualTo(first));
            Assert.That(combat.NextInt(100), Is.EqualTo(three));
            Assert.That(BattleRandom.Combat(seed).NextInt(100), Is.EqualTo(one));
            Assert.Throws<ArgumentOutOfRangeException>(() => combat.NextInt(0));
        }
    }
}
