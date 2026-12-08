using System;
using NUnit.Framework;
using Ludo.Core;

namespace Ludo.Tests
{
    public class EngagementTests
    {
        [Test]
        public void RemindersStartTomorrowEveningAndStopAfterAFewDays()
        {
            var times = EngagementRules.ReminderTimes(new DateTime(2026, 12, 31, 23, 50, 0));
            Assert.AreEqual(EngagementRules.ReminderDays, times.Length);
            Assert.AreEqual(new DateTime(2027, 1, 1, EngagementRules.ReminderHour, 0, 0), times[0]);
            Assert.AreEqual(times[0].AddDays(1), times[1]);
        }

        [Test]
        public void TheRatingIsAskedOnlyAfterAFewWinsAndNotOften()
        {
            var now = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc);
            Assert.IsFalse(EngagementRules.ShouldAskReview(2, 0, default, now));
            Assert.IsTrue(EngagementRules.ShouldAskReview(3, 0, default, now));
            Assert.IsFalse(EngagementRules.ShouldAskReview(9, 1, now.AddDays(-10), now));
            Assert.IsTrue(EngagementRules.ShouldAskReview(9, 1, now.AddDays(-61), now));
            Assert.IsFalse(EngagementRules.ShouldAskReview(99, EngagementRules.MaxReviewAsks, now.AddDays(-999), now));
        }
    }
}
