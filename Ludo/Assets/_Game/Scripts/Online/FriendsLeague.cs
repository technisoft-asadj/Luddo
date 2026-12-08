using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ludo.Core;

namespace Ludo.Online
{
    /// <summary>The friends league: this week's ranked points of you and your friends, and who won last week.</summary>
    public static class FriendsLeague
    {
        public static int PointsIn(PlayerStats s, string weekId) =>
            s.weekId == weekId ? s.weeklyPoints : s.lastWeekId == weekId ? s.lastWeekPoints : 0;

        /// <summary>The table as text, best first.</summary>
        public static string Table(IReadOnlyList<PlayerStats> players, PlayerStats me, DateTime utcNow)
        {
            string week = WeeklyCup.WeekId(utcNow), before = WeeklyCup.WeekId(utcNow.AddDays(-7));
            var text = new StringBuilder();
            var best = players.Where(p => PointsIn(p, before) > 0).OrderByDescending(p => PointsIn(p, before)).FirstOrDefault();
            if (best != null) text.Append("Last week's champion: ").Append(ReferenceEquals(best, me) ? "YOU" : best.name).Append("\n\n");
            int place = 1;
            foreach (var p in players.OrderByDescending(p => PointsIn(p, week)).Take(12))
                text.Append(place++).Append(".  ").Append(ReferenceEquals(p, me) ? "You" : p.name).Append("   ").Append(PointsIn(p, week)).Append(" pts\n");
            if (players.Count < 2) text.Append("\nAdd friends to start a league!");
            return text.ToString();
        }

        public static async Task<string> LoadAsync()
        {
            var mine = await StatsService.LoadMineAsync();
            if (!StatsService.Loaded) return "Connect to the internet to see your league.";
            var all = new List<PlayerStats> { mine };
            if (await SocialService.StartAsync())
            {
                var loads = SocialService.Friends().Select(f => StatsService.LoadOfAsync(f.Id)).ToArray();
                all.AddRange((await Task.WhenAll(loads)).Where(s => s != null));
            }
            return Table(all, mine, DateTime.UtcNow);
        }
    }
}
