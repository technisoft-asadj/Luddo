using System;

namespace Ludo.Core
{
    public enum MissionKind { Capture, RollSix, Win, BringHome, Play, Revenge }

    public readonly struct Mission
    {
        public readonly MissionKind Kind;
        public readonly int Target;
        public readonly int Coins;
        public readonly string Text;
        public Mission(MissionKind kind, int target, int coins, string text) { Kind = kind; Target = target; Coins = coins; Text = text; }
    }

    /// <summary>
    /// Three small tasks a day and a bonus chest for finishing all of them. The three are worked out from the date, so every
    /// phone shows the same ones with no server. Claimed ones are a bit mask: bits 0-2 the missions, bit 3 the chest.
    /// </summary>
    public static class Missions
    {
        public const int PerDay = 3;
        public const int ChestCoins = 300;
        public const int ChestBit = PerDay;

        public static readonly Mission[] Pool =
        {
            new Mission(MissionKind.Capture,   3, 150, "Capture 3 pawns"),
            new Mission(MissionKind.RollSix,   5, 100, "Roll 5 sixes"),
            new Mission(MissionKind.Win,       1, 150, "Win a match"),
            new Mission(MissionKind.BringHome, 4, 150, "Bring 4 pawns home"),
            new Mission(MissionKind.Play,      2, 100, "Finish 2 matches"),
            new Mission(MissionKind.Revenge,   1, 150, "Take your revenge once")
        };

        /// <summary>Today's three (never the same one twice). 'day' is a DailyReward.DayKey number.</summary>
        public static Mission[] For(int day)
        {
            var random = new Random(day);
            var order = new int[Pool.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            var picked = new Mission[PerDay];
            for (int i = 0; i < PerDay; i++)
            {
                int j = i + random.Next(order.Length - i);
                int t = order[i]; order[i] = order[j]; order[j] = t;
                picked[i] = Pool[order[i]];
            }
            return picked;
        }

        public static bool IsClaimed(int mask, int index) => (mask & (1 << index)) != 0;

        public static bool AllClaimed(int mask) => (mask & ((1 << PerDay) - 1)) == (1 << PerDay) - 1;
    }

    /// <summary>Coins for winning ranked matches in a row, and for ending somebody else's run.</summary>
    public static class StreakRules
    {
        public const int FlameFrom = 3;            // wins in a row that put a flame on the picture
        public const int ThreeCoins = 100;
        public const int FiveCoins = 250;          // at 5 wins and every 5 after that
        public const int BreakerCoins = 150;

        /// <summary>The bonus for the win that makes the run this long.</summary>
        public static int BonusFor(int streak) => streak == 3 ? ThreeCoins : streak > 0 && streak % 5 == 0 ? FiveCoins : 0;
    }

    /// <summary>What a finished Weekly Cup pays, by final place (1 = first).</summary>
    public static class CupPrizes
    {
        public const string WinnerDice = "champion";

        public static int CoinsFor(int place) =>
            place <= 0 ? 0 : place == 1 ? 3000 : place == 2 ? 2000 : place == 3 ? 1000 : place <= 10 ? 300 : 0;
    }
}
