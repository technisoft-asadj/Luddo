using System;
using NUnit.Framework;
using Ludo.Core;
using Ludo.Online;

namespace Ludo.Tests
{
    public class MatchSettleTests
    {
        [Test]
        public void ARematchInTheSameRoomGetsItsOwnId()
        {
            Assert.AreNotEqual(MatchRecorder.IdFor("room", "aaa"), MatchRecorder.IdFor("room", "bbb"));
        }

        [Test]
        public void EveryPhoneAndARepeatedSaveUseTheSameIdForOneMatch()
        {
            Assert.AreEqual("room-aaa", MatchRecorder.IdFor("room", "aaa"));
            Assert.AreEqual("room", MatchRecorder.IdFor("room", ""));
            Assert.AreEqual("room-ab", MatchRecorder.IdFor("room", "a,b"));      // commas separate the saved ids
        }

        [Test]
        public void BothMatchesOfARematchAreSavedAsDifferentMatches()
        {
            var stats = new PlayerStats();
            var first = new MatchOutcome { matchId = MatchRecorder.IdFor("room", "aaa"), mode = MatchMode.Casual, result = ResultKind.Win, coins = 40 };
            var second = first;
            second.matchId = MatchRecorder.IdFor("room", "bbb");

            StatsService.Apply(stats, first, DateTime.UtcNow);
            CollectionAssert.DoesNotContain(stats.recent.Split(','), second.matchId);
            StatsService.Apply(stats, second, DateTime.UtcNow);

            Assert.AreEqual(2, stats.games);
            Assert.AreEqual(80, stats.coins);
        }

        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(4, true)]
        public void HostLeavingCancelsOnlyWhenOthersAreStillPlaying(int people, bool cancels)
        {
            Assert.AreEqual(cancels, MatchReplay.HostLeftCancels(people));
        }
    }
}
