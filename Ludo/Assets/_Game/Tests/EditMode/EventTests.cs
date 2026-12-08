using System;
using NUnit.Framework;
using Ludo.Core;
using Ludo.Online;

namespace Ludo.Tests
{
    public class EventTests
    {
        [Test]
        public void EachWeekendHasTheNextEvent()
        {
            var saturday = new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc);
            Assert.IsTrue(WeekendEvents.IsWeekend(saturday));
            Assert.IsFalse(WeekendEvents.IsWeekend(saturday.AddDays(-3)));
            for (int w = 0; w < 4; w++)
                Assert.AreEqual(((int)WeekendEvents.KindOf(saturday) + w) % 4, (int)WeekendEvents.KindOf(saturday.AddDays(7 * w)));
        }

        [Test]
        public void TwoPawnGamesStartWithTwoAlreadyHome()
        {
            var game = new LudoGame(new[] { 0, 2 }, new RulesConfig().WithPawnsAlreadyHome(2), new QueuedDiceSource());
            int home = 0;
            for (int t = 0; t < Board.TokensPerPlayer; t++)
                if (Board.IsFinished(game.State.GetProgress(0, t))) home++;
            Assert.AreEqual(2, home);
        }

        [Test]
        public void TheLeagueRemembersLastWeek()
        {
            var monday = new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);
            var stats = new PlayerStats { name = "A" };
            StatsService.Apply(stats, new MatchOutcome { matchId = "1", mode = MatchMode.Ranked, result = ResultKind.Win }, monday.AddDays(-7));
            StatsService.Apply(stats, new MatchOutcome { matchId = "2", mode = MatchMode.Ranked, result = ResultKind.Loss }, monday);
            Assert.AreEqual(WeeklyCup.WinPoints, FriendsLeague.PointsIn(stats, WeeklyCup.WeekId(monday.AddDays(-7))));
            Assert.AreEqual(WeeklyCup.PlayPoints, FriendsLeague.PointsIn(stats, WeeklyCup.WeekId(monday)));
        }
    }
}
