using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using Ludo.Core;
using Ludo.Services;

namespace Ludo.Game
{
    /// <summary>
    /// The things that bring a player back: the daily reminder and the rating question. It lives across scenes; the game tells
    /// it when a match ends, and it acts later, back on the menu, never on top of a match or a result screen.
    /// </summary>
    public sealed class Engagement : MonoBehaviour
    {
        const string MatchesKey = "ludo.engage.matches";
        const string WinsKey = "ludo.engage.wins";
        const string PermissionKey = "ludo.engage.permissionAsked";
        const string AskedKey = "ludo.engage.reviews";
        const string LastAskKey = "ludo.engage.reviewAt";

        static bool wonJustNow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            wonJustNow = false;
            var go = new GameObject("Engagement");
            DontDestroyOnLoad(go);
            go.AddComponent<Engagement>();
        }

        /// <summary>A match reached its result screen. 'won': the person holding this phone won it.</summary>
        public static void MatchFinished(bool won)
        {
            PlayerPrefs.SetInt(MatchesKey, PlayerPrefs.GetInt(MatchesKey, 0) + 1);
            if (won) PlayerPrefs.SetInt(WinsKey, PlayerPrefs.GetInt(WinsKey, 0) + 1);
            PlayerPrefs.Save();
            wonJustNow = won;
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            GameSettings.Changed += OnSettingsChanged;
            ReminderService.Cancel();                    // the player is here: nothing to remind them of
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            GameSettings.Changed -= OnSettingsChanged;
        }

        void OnSettingsChanged()
        {
            if (!GameSettings.Reminder) ReminderService.Cancel();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) { ReminderService.Cancel(); return; }
            // only after a first match: before that the player has not been asked and has nothing to come back for
            if (GameSettings.Reminder && PlayerPrefs.GetInt(MatchesKey, 0) > 0) ReminderService.Schedule(DateTime.Now);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Menu") StartCoroutine(OnMenu());
        }

        IEnumerator OnMenu()
        {
            yield return new WaitForSecondsRealtime(1.2f);          // let the menu appear first
            if (SceneManager.GetActiveScene().name != "Menu") yield break;

            if (PlayerPrefs.GetInt(MatchesKey, 0) > 0 && PlayerPrefs.GetInt(PermissionKey, 0) == 0 && GameSettings.Reminder)
            {
                PlayerPrefs.SetInt(PermissionKey, 1);
                PlayerPrefs.Save();
                yield return ReminderService.RequestPermission();
                wonJustNow = false;                                  // one question at a time
                yield break;
            }

            if (!wonJustNow) yield break;
            wonJustNow = false;
            int asked = PlayerPrefs.GetInt(AskedKey, 0);
            DateTime last;
            DateTime.TryParse(PlayerPrefs.GetString(LastAskKey, ""), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out last);
            if (!EngagementRules.ShouldAskReview(PlayerPrefs.GetInt(WinsKey, 0), asked, last, DateTime.UtcNow)) yield break;
            PlayerPrefs.SetInt(AskedKey, asked + 1);
            PlayerPrefs.SetString(LastAskKey, DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            ReviewService.Ask();
        }
    }
}
