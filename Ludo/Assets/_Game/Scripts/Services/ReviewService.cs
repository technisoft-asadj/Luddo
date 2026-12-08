using System;
using UnityEngine;

namespace Ludo.Services
{
    /// <summary>
    /// Google Play's own in-app rating window (Plugins/Android/LudoReview.java). Only for the copy installed from Google Play,
    /// so the Amazon build never shows it. Google decides whether the window appears and never says what the player did.
    /// </summary>
    public static class ReviewService
    {
        public static void Ask()
        {
            if (Application.platform != RuntimePlatform.Android || Application.installerName != "com.android.vending") return;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var review = new AndroidJavaClass("com.devorbit.ludofight.LudoReview"))
                    review.CallStatic("ask", activity);
            }
            catch (Exception e) { Debug.LogWarning("[Ludo] Rating window: " + e.Message); }
        }
    }
}
