using NUnit.Framework;
using Ludo.Core;

namespace Ludo.Tests
{
    public class MatchFunTests
    {
        static MoveResult Capture(int mover, int victim) =>
            new MoveResult(new Move(mover, 0, 1, 2, 1), new[] { new TokenRef(victim, 0) }, false, false, true);

        [Test]
        public void CapturingYourCaptorIsRevengeOnce()
        {
            var tracker = new MatchTracker();
            tracker.Moved(Capture(1, 0));
            Assert.IsFalse(tracker.LastWasRevenge);
            tracker.Moved(Capture(0, 1));
            Assert.IsTrue(tracker.LastWasRevenge);
            tracker.Moved(Capture(0, 1));
            Assert.IsFalse(tracker.LastWasRevenge);
        }

        [Test]
        public void TitlesGoToTheBusiestPlayers()
        {
            var tracker = new MatchTracker();
            tracker.Moved(Capture(1, 0));
            tracker.Moved(Capture(1, 0));
            for (int i = 0; i < 3; i++) tracker.Rolled(new RollResult(0, 6, new Move[0], PassReason.None));
            var awards = tracker.Awards(2);
            Assert.AreEqual("Hunter", awards[0].Title);
            Assert.AreEqual(1, awards[0].Player);
            Assert.AreEqual("Lucky", awards[1].Title);
            Assert.AreEqual(0, awards[1].Player);
        }

        [Test]
        public void MatchPointNeedsThreePawnsHome()
        {
            var config = new RulesConfig();
            var state = new GameState(new[] { 0, 2 });
            Assert.IsFalse(MatchTracker.OnMatchPoint(state, config, 0));
            for (int t = 0; t < 3; t++) state.SetProgress(0, t, Board.FinishProgress);
            Assert.IsTrue(MatchTracker.OnMatchPoint(state, config, 0));
            Assert.IsFalse(MatchTracker.OnMatchPoint(state, config, 1));
        }

        [Test]
        public void PaidReactionsNeverTouchTheTableEntry()
        {
            Assert.IsTrue(Reactions.CanAfford(0, 0, 500));
            Assert.IsFalse(Reactions.CanAfford(3, 510, 500));
            Assert.IsTrue(Reactions.CanAfford(3, 520, 500));
            Assert.IsFalse(Reactions.CanAfford(99, 9999, 0));
            foreach (var r in Reactions.All)
                if (!r.Throwable) Assert.IsTrue(ChatEmoji.IsKnown(r.Emoji));
                else Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.Sprite>("Throw/emoji_u" + ChatEmoji.Name(r.Emoji)), "picture of " + ChatEmoji.Name(r.Emoji));
        }
    }
}
