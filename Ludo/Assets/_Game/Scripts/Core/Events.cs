using System;

namespace Ludo.Core
{
    public enum WeekendKind { DoubleCoins = 0, CaptureHunt = 1, FeaturedMode = 2, TwoPawns = 3 }

    /// <summary>
    /// A different event every Saturday and Sunday (UTC), worked out from the date so no server is needed. Online events only
    /// change coins; the one that changes the rules (two pawns) is played against the computer or on one phone, so phones with
    /// different versions can never disagree about a match.
    /// </summary>
    public static class WeekendEvents
    {
        public const int CaptureCoins = 15;
        public const int CaptureCap = 8;
        public const int FeaturedCoins = 200;

        static readonly GameMode[] Featured = { GameMode.Blitz, GameMode.Arrow, GameMode.Master, GameMode.TeamUp };

        static int WeekNumber(DateTime utcNow) => (int)((WeeklyCup.WeekStart(utcNow) - new DateTime(2026, 1, 5)).TotalDays / 7);

        /// <summary>The event of the weekend that belongs to this week (running or still to come).</summary>
        public static WeekendKind KindOf(DateTime utcNow) => (WeekendKind)(((WeekNumber(utcNow) % 4) + 4) % 4);

        public static GameMode FeaturedModeOf(DateTime utcNow) => Featured[(((WeekNumber(utcNow) / 4) % Featured.Length) + Featured.Length) % Featured.Length];

        public static bool IsWeekend(DateTime utcNow) => utcNow.DayOfWeek == DayOfWeek.Saturday || utcNow.DayOfWeek == DayOfWeek.Sunday;

        public static bool IsOn(WeekendKind kind, DateTime utcNow) => IsWeekend(utcNow) && KindOf(utcNow) == kind;

        public static string Name(WeekendKind kind) =>
            kind == WeekendKind.DoubleCoins ? "Double Coins"
            : kind == WeekendKind.CaptureHunt ? "Capture Hunt"
            : kind == WeekendKind.FeaturedMode ? "Featured Mode"
            : "Two-Pawn Weekend";
    }

    /// <summary>The knockout cup against the computer: three rounds, each harder, one prize a day.</summary>
    public static class Knockout
    {
        public const int Rounds = 3;
        public const int PrizeCoins = 500;

        public static string RoundName(int round) => round <= 0 ? "Quarter-final" : round == 1 ? "Semi-final" : "Final";
    }
}
