using System;
using NUnit.Framework;
using Ludo.Core;
using Ludo.Online;

namespace Ludo.Tests
{
    public class MissionTests
    {
        [Test]
        public void ThreeDifferentMissionsAndTheSameOnesAllDay()
        {
            for (int day = 20261201; day <= 20261231; day++)
            {
                var a = Missions.For(day);
                Assert.AreEqual(3, a.Length);
                Assert.AreNotEqual(a[0].Kind, a[1].Kind);
                Assert.AreNotEqual(a[0].Kind, a[2].Kind);
                Assert.AreNotEqual(a[1].Kind, a[2].Kind);
                Assert.AreEqual(a[0].Kind, Missions.For(day)[0].Kind);
            }
        }

        [Test]
        public void TheChestNeedsAllThreeClaimed()
        {
            Assert.IsFalse(Missions.AllClaimed(3));
            Assert.IsTrue(Missions.AllClaimed(7));
        }

        [Test]
        public void StreakPaysAtThreeAndEveryFive()
        {
            Assert.AreEqual(0, StreakRules.BonusFor(2));
            Assert.AreEqual(StreakRules.ThreeCoins, StreakRules.BonusFor(3));
            Assert.AreEqual(StreakRules.FiveCoins, StreakRules.BonusFor(5));
            Assert.AreEqual(StreakRules.FiveCoins, StreakRules.BonusFor(10));
        }

        [Test]
        public void OnlyRankedResultsMoveTheRankedStreak()
        {
            var stats = new PlayerStats();
            var win = new MatchOutcome { matchId = "a", mode = MatchMode.Ranked, result = ResultKind.Win };
            StatsService.Apply(stats, win, DateTime.UtcNow);
            StatsService.Apply(stats, new MatchOutcome { matchId = "b", mode = MatchMode.Casual, result = ResultKind.Loss }, DateTime.UtcNow);
            Assert.AreEqual(1, stats.rankedStreak);
            StatsService.Apply(stats, new MatchOutcome { matchId = "c", mode = MatchMode.Ranked, result = ResultKind.Loss }, DateTime.UtcNow);
            Assert.AreEqual(0, stats.rankedStreak);
        }

        [Test]
        public void CupPrizesAndTheWinnersDice()
        {
            Assert.AreEqual(3000, CupPrizes.CoinsFor(1));
            Assert.AreEqual(300, CupPrizes.CoinsFor(10));
            Assert.AreEqual(0, CupPrizes.CoinsFor(11));
            var dice = DiceSkins.Get(CupPrizes.WinnerDice);
            Assert.AreEqual(CupPrizes.WinnerDice, dice.Id);
            Assert.IsFalse(dice.IsBuyable);
            Assert.IsFalse(DiceSkins.IsOwned(dice.Id, 100, 99999, ""));
        }
    }
}
