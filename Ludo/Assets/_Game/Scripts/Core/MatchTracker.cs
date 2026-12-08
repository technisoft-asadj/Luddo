using System.Collections.Generic;

namespace Ludo.Core
{
    /// <summary>One end-of-match title and the player who earned it.</summary>
    public readonly struct Award
    {
        public readonly int Player;
        public readonly string Title;
        public Award(int player, string title) { Player = player; Title = title; }
    }

    /// <summary>
    /// Listens to one match and remembers what makes a story of it: who captured whom, revenge, sixes rolled. It only counts;
    /// it never changes the game. Fed by the engine's own events, so a replay after a reconnect counts the same.
    /// </summary>
    public sealed class MatchTracker
    {
        readonly int[] captures = new int[Board.MaxPlayers];
        readonly int[] sixes = new int[Board.MaxPlayers];
        readonly int[] lost = new int[Board.MaxPlayers];
        readonly int[] capturedBy = { -1, -1, -1, -1 };        // who last sent one of my pawns home (not yet paid back)

        /// <summary>The last move captured the player who had captured the mover.</summary>
        public bool LastWasRevenge { get; private set; }

        public int Captures(int player) => captures[player];
        public int Sixes(int player) => sixes[player];

        public void Attach(LudoGame game)
        {
            game.Rolled += Rolled;
            game.Moved += Moved;
        }

        public void Rolled(RollResult roll)
        {
            if (roll.Value == 6) sixes[roll.Player]++;
        }

        public void Moved(MoveResult move)
        {
            LastWasRevenge = false;
            int mover = move.Move.Player;
            foreach (var c in move.Captured)
            {
                captures[mover]++;
                lost[c.Player]++;
                if (capturedBy[mover] == c.Player) { LastWasRevenge = true; capturedBy[mover] = -1; }
                capturedBy[c.Player] = mover;
            }
        }

        /// <summary>"Hunter" (most captures), "Lucky" (most sixes), "Target" (most pawns sent home). Ties: the first player.</summary>
        public List<Award> Awards(int players)
        {
            var list = new List<Award>(3);
            Add(list, captures, players, 2, "Hunter");
            Add(list, sixes, players, 3, "Lucky");
            Add(list, lost, players, 3, "Target");
            return list;
        }

        static void Add(List<Award> list, int[] counts, int players, int atLeast, string title)
        {
            int best = 0;
            for (int p = 1; p < players; p++) if (counts[p] > counts[best]) best = p;
            if (counts[best] >= atLeast) list.Add(new Award(best, title));
        }

        /// <summary>Could this player's very next pawn home win the match?</summary>
        public static bool OnMatchPoint(GameState state, RulesConfig config, int player)
        {
            int finished = 0, near = 0;
            for (int t = 0; t < Board.TokensPerPlayer; t++)
            {
                int progress = state.GetProgress(player, t);
                if (Board.IsFinished(progress)) finished++;
                else if (Board.IsInHomeColumn(progress)) near++;
            }
            if (config.Mode == GameMode.Blitz) return near > 0;
            if (finished != Board.TokensPerPlayer - 1) return false;
            if (!state.Teams) return true;
            for (int p = 0; p < state.PlayerCount; p++)
                if (p != player && state.SameTeam(p, player) && !Rules.IsDone(state, p)) return false;
            return true;
        }
    }
}
