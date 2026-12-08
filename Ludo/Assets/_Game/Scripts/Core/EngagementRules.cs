using System;

namespace Ludo.Core
{
    /// <summary>When to remind a player to come back, and when to ask for a Play Store rating. Pure, so it can be tested.</summary>
    public static class EngagementRules
    {
        public const int ReminderHour = 19;          // the evening, in the phone's own time
        public const int ReminderDays = 3;           // after this many unanswered evenings the game stays quiet
        public const int WinsBeforeReview = 3;
        public const int DaysBetweenReviews = 60;
        public const int MaxReviewAsks = 3;

        /// <summary>
        /// The reminders to schedule when the player leaves the game: one each evening from TOMORROW (they have just played
        /// today), for a few days only.
        /// </summary>
        public static DateTime[] ReminderTimes(DateTime localNow)
        {
            var times = new DateTime[ReminderDays];
            var first = localNow.Date.AddDays(1).AddHours(ReminderHour);
            for (int i = 0; i < times.Length; i++) times[i] = first.AddDays(i);
            return times;
        }

        /// <summary>The text of the n-th reminder (0 = tomorrow).</summary>
        public static string ReminderText(int index)
        {
            switch (index)
            {
                case 0: return "Your daily reward is ready. Come and collect it!";
                case 1: return "A free chest is waiting for you. Time for a quick match?";
                default: return "Your friends are rolling the dice. Join them!";
            }
        }

        /// <summary>Ask only after a few wins, and never often. Google itself also decides whether its window appears.</summary>
        public static bool ShouldAskReview(int wins, int asked, DateTime lastAskedUtc, DateTime utcNow)
        {
            if (wins < WinsBeforeReview || asked >= MaxReviewAsks) return false;
            return asked == 0 || (utcNow - lastAskedUtc).TotalDays >= DaysBetweenReviews;
        }
    }
}
