using NUnit.Framework;
using VampireService.Data;
using VampireService.Data.Enums;

namespace VampireService.Tests.Data
{
    [TestFixture]
    public class CombatStatsTests
    {
        [Test]
        public void With_DeltaBelowFloor_ClampsMaxHpToOne()
        {
            var stats = new CombatStats(3, 2, 2);

            var result = stats.With(StatKind.MaxHp, -10);

            Assert.That(result.MaxHp, Is.EqualTo(1));
        }
    }
}
