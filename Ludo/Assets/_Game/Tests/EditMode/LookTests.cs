using NUnit.Framework;
using Ludo.Core;

namespace Ludo.Tests
{
    public class LookTests
    {
        [Test]
        public void UnknownLooksFallBackToTheDefaults()
        {
            Assert.AreEqual("rings", Looks.Worn("", LookKind.Capture));
            Assert.AreEqual("rings", Looks.Worn("lasers,jump", LookKind.Capture));
            Assert.AreEqual("plain", Looks.Worn(null, LookKind.Pawn));
        }

        [Test]
        public void WearingOneThingKeepsTheRest()
        {
            var look = Looks.Wear(Looks.Wear("", LookKind.Pawn, "crown"), LookKind.Frame, "gold");
            Assert.AreEqual("crown", Looks.Worn(look, LookKind.Pawn));
            Assert.AreEqual("gold", Looks.Worn(look, LookKind.Frame));
            Assert.AreEqual("jump", Looks.Worn(look, LookKind.Dance));
        }

        [Test]
        public void FreeThingsAreOwnedAndBoughtOnesAreRemembered()
        {
            Assert.IsTrue(Looks.IsOwned("", LookKind.Board, "classic"));
            Assert.IsFalse(Looks.IsOwned("", LookKind.Frame, "fire"));
            var owned = Looks.Add("", LookKind.Frame, "fire");
            Assert.IsTrue(Looks.IsOwned(owned, LookKind.Frame, "fire"));
            Assert.IsFalse(Looks.IsOwned(owned, LookKind.Capture, "fire"));      // the same word, another kind
        }

        [Test]
        public void EveryKindHasAtMostFourItems()
        {
            for (int k = 0; k < Looks.Kinds; k++)
            {
                int n = System.Array.FindAll(Looks.All, i => (int)i.Kind == k).Length;
                Assert.That(n, Is.InRange(1, 4));
            }
        }
    }
}
