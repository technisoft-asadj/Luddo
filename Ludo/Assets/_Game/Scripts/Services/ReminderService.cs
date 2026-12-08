using System;
using System.Collections;
using UnityEngine;
using Ludo.Core;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

namespace Ludo.Services
{
    /// <summary>The daily "come back" notification (Android only; does nothing in the Editor). The only class that talks to
    /// the notifications package.</summary>
    public static class ReminderService
    {
        const string Channel = "ludo_daily";

        static bool OnPhone => Application.platform == RuntimePlatform.Android;

        /// <summary>Android 13 and newer: ask the player to allow notifications. Older phones allow them already.</summary>
        public static IEnumerator RequestPermission()
        {
#if UNITY_ANDROID
            if (!OnPhone) yield break;
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending) yield return null;
#else
            yield break;
#endif
        }

        /// <summary>Forget every reminder still waiting (the player is here, or switched them off).</summary>
        public static void Cancel()
        {
#if UNITY_ANDROID
            if (!OnPhone) return;
            try { AndroidNotificationCenter.CancelAllNotifications(); }
            catch (Exception e) { Debug.LogWarning("[Ludo] Cancelling reminders: " + e.Message); }
#endif
        }

        /// <summary>Plan the next few evenings, replacing anything planned before.</summary>
        public static void Schedule(DateTime localNow)
        {
#if UNITY_ANDROID
            if (!OnPhone) return;
            try
            {
                Cancel();
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
                {
                    Id = Channel, Name = "Daily reminder", Description = "One reminder a day when rewards are waiting",
                    Importance = Importance.Default
                });
                var times = EngagementRules.ReminderTimes(localNow);
                for (int i = 0; i < times.Length; i++)
                    AndroidNotificationCenter.SendNotification(new AndroidNotification
                    {
                        Title = "Ludo Fight", Text = EngagementRules.ReminderText(i), FireTime = times[i], ShouldAutoCancel = true
                    }, Channel);
            }
            catch (Exception e) { Debug.LogWarning("[Ludo] Planning reminders: " + e.Message); }
#endif
        }
    }
}
