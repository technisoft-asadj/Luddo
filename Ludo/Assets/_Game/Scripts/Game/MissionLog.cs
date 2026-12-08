using System;
using UnityEngine;
using Ludo.Core;

namespace Ludo.Game
{
    /// <summary>Today's mission progress, kept on the phone so offline matches count too. A new day starts from zero.</summary>
    public static class MissionLog
    {
        const string Key = "ludo.missions";

        public static int Today => DailyReward.DayKey(DateTime.Now);

        public static event Action Changed;

        public static int[] Progress()
        {
            var parts = PlayerPrefs.GetString(Key, "").Split(',');
            var progress = new int[Missions.PerDay];
            if (parts.Length != Missions.PerDay + 1 || parts[0] != Today.ToString()) return progress;
            for (int i = 0; i < Missions.PerDay; i++) int.TryParse(parts[i + 1], out progress[i]);
            return progress;
        }

        public static void Record(MissionKind kind, int amount = 1)
        {
            if (amount <= 0) return;
            var today = Missions.For(Today);
            var progress = Progress();
            bool changed = false;
            for (int i = 0; i < today.Length; i++)
            {
                if (today[i].Kind != kind || progress[i] >= today[i].Target) continue;
                progress[i] = Math.Min(today[i].Target, progress[i] + amount);
                changed = true;
            }
            if (!changed) return;
            PlayerPrefs.SetString(Key, Today + "," + string.Join(",", progress));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
