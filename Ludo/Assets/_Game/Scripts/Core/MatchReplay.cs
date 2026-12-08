using System.Collections.Generic;

namespace Ludo.Core
{
    /// <summary>
    /// The story of an online match as a list of numbers: 1..6 = the dice showed that, 10+n = move number n was picked.
    /// A phone that was away plays the story again instantly on a fresh engine and ends in exactly the same position as
    /// everybody else (the engine is deterministic). Pure and unit-tested; GameController only uses it.
    /// </summary>
    public static class MatchReplay
    {
        public const int PickBase = 10;

        /// <summary>
        /// The host left, so the match cannot go on. With only one other person ('people' = 2, counting the host) that person
        /// wins by forfeit; with more still at the table nobody can be named the winner, so the match is cancelled.
        /// </summary>
        public static bool HostLeftCancels(int people) => people > 2;
        /// <summary>The player ran out of time: nothing was rolled or moved and the turn passed on. Announced in place of a dice value
        /// (waiting to roll) or as pick -1 (waiting to pick, 10 + -1), so both end up as this number in the story.</summary>
        public const int SkipEvent = 9;

        /// <summary>
        /// When every legal move is the same move (several tokens in the base, or the same number rolled twice), nobody is asked
        /// to choose: the first one is played. Different numbers are a real choice (6 first or 5 first).
        /// </summary>
        public static bool OnlyOneChoice(RollResult roll) => OnlyOneChoice(roll.LegalMoves);

        public static bool OnlyOneChoice(IReadOnlyList<Move> moves)
        {
            for (int i = 1; i < moves.Count; i++)
                if (moves[i].From != moves[0].From || moves[i].Roll != moves[0].Roll) return false;
            return moves.Count > 0;
        }

        /// <summary>
        /// Play the story on 'game' (which must be new and use 'dice'). Returns the moves still waiting for a pick (as a
        /// RollResult), or null when the story ends where nobody has to choose (between turns, or waiting for a roll).
        /// </summary>
        public static RollResult Apply(LudoGame game, QueuedDiceSource dice, IEnumerable<int> story)
        {
            RollResult waiting = null;
            foreach (int e in story)
            {
                if (e == SkipEvent)                                                // the player ran out of time: the turn passed on
                {
                    game.SkipTurn();
                    waiting = null;
                }
                else if (e < PickBase)
                {
                    dice.Push(e);
                    var roll = game.Roll();
                    waiting = null;
                    if (roll.Pass != PassReason.None || roll.RollAgain) continue;   // the engine handed the turn on, or rolls again
                    waiting = AutoPlay(game);
                }
                else if (waiting != null)
                {
                    int index = System.Math.Max(0, System.Math.Min(e - PickBase, waiting.LegalMoves.Length - 1));
                    game.Play(waiting.LegalMoves[index]);
                    waiting = game.Phase == TurnPhase.WaitingForMove ? AutoPlay(game) : null;
                }
            }
            return waiting;
        }

        /// <summary>Play every move that needs no pick (no pick is announced for those); return the choice that is left, if any.</summary>
        static RollResult AutoPlay(LudoGame game)
        {
            while (game.Phase == TurnPhase.WaitingForMove)
            {
                var moves = new Move[game.LegalMoves.Count];
                for (int i = 0; i < moves.Length; i++) moves[i] = game.LegalMoves[i];
                if (!OnlyOneChoice(moves)) return new RollResult(game.CurrentPlayer, game.LastRoll, moves, PassReason.None);
                game.Play(moves[0]);
            }
            return null;
        }
    }
}
