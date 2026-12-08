using System;
using System.Threading.Tasks;
using Unity.Services.Leaderboards;
using UnityEngine;
using Ludo.Core;

namespace Ludo.Online
{
    /// <summary>
    /// The Weekly Cup's standing and last week's prize. Prizes are read from the leaderboard's archive of the week that just
    /// ended, so the board must be set to reset every Monday WITH archiving on; without that nothing is paid (and nothing breaks).
    /// Groups of ~30 are a setting of the board itself (a bucketed leaderboard): the places read here are then places in the group.
    /// </summary>
    public static class CupService
    {
        /// <summary>"#4 - 3 pts to pass #3", or "" when not known.</summary>
        public static string Standing { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Standing = "";

        public static async Task<string> RefreshStandingAsync()
        {
            try
            {
                if (!await OnlineService.ConnectAsync()) return Standing;
                var near = await LeaderboardsService.Instance.GetPlayerRangeAsync(LeaderboardService.WeeklyBoard, new GetPlayerRangeOptions { RangeLimit = 1 });
                var rows = near.Results;
                int me = rows.FindIndex(r => r.PlayerId == OnlineService.PlayerId);
                if (me < 0) return Standing = "";
                Standing = Describe(rows[me].Rank + 1, me > 0 ? (int)(rows[me - 1].Score - rows[me].Score) : 0);
            }
            catch (Exception e) { Debug.Log("[Ludo] Cup standing: " + e.Message); Standing = ""; }     // no score this week yet
            return Standing;
        }

        public static string Describe(int place, int behind) =>
            place == 1 ? "You lead the cup!"
            : behind <= 0 ? "You are #" + place + " - one more win to climb"
            : "#" + place + " - " + behind + (behind == 1 ? " pt" : " pts") + " behind #" + (place - 1);

        /// <summary>My place in the week that just ended if it has not been collected yet (0 = nothing to celebrate).</summary>
        public static async Task<int> CollectLastWeekAsync()
        {
            try
            {
                await StatsService.LoadMineAsync();
                if (!StatsService.Loaded) return 0;
                var versions = await LeaderboardsService.Instance.GetVersionsAsync(LeaderboardService.WeeklyBoard);
                if (versions?.Results == null || versions.Results.Count == 0) return 0;
                var last = versions.Results[0];
                foreach (var v in versions.Results) if (v.End > last.End) last = v;
                if (StatsService.Mine.cupPaid == last.Id || DateTime.UtcNow - last.End.ToUniversalTime() > TimeSpan.FromDays(7)) return 0;
                var entry = await LeaderboardsService.Instance.GetVersionPlayerScoreAsync(LeaderboardService.WeeklyBoard, last.Id);
                int place = entry.Rank + 1;
                return await StatsService.PayCupAsync(last.Id, place) ? place : 0;
            }
            catch (Exception e) { Debug.Log("[Ludo] Cup prize: " + e.Message); return 0; }
        }
    }
}
