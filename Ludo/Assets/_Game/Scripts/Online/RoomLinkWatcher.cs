using UnityEngine;
using Ludo.Core;
using Ludo.Game;

namespace Ludo.Online
{
    /// <summary>
    /// Lives for the whole app. Passes friend invites to the menu's pop-up, and remembers a tapped room link until the
    /// menu is ready for it (after the splash, after a first-time login, or after the match being played).
    /// </summary>
    public sealed class RoomLinkWatcher : MonoBehaviour
    {
        const int SplashScreenIndex = 0, WelcomeScreenIndex = 14, RoomScreenIndex = 9;
        const float KeepSeconds = 600f;                              // after this the room is surely gone

        string code = "";
        float until;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("RoomLinkWatcher");
            DontDestroyOnLoad(go);
            go.AddComponent<RoomLinkWatcher>();
        }

        void Awake()
        {
            Application.deepLinkActivated += Take;
            SocialService.InviteReceived += OnInvite;
            Take(Application.absoluteURL);                           // the link that started the app
        }

        void OnDestroy()
        {
            Application.deepLinkActivated -= Take;
            SocialService.InviteReceived -= OnInvite;
        }

        void Take(string url)
        {
            if (!RoomLink.TryParse(url, out string found)) return;
            code = found;
            until = Time.realtimeSinceStartup + KeepSeconds;
        }

        static InviteListener Popup() => FindFirstObjectByType<InviteListener>(FindObjectsInactive.Include);

        void OnInvite(RoomInvite invite, string fromUserId)
        {
            var popup = Popup();
            if (popup != null) popup.Offer(invite, fromUserId);      // in a match there is no menu: the invite is dropped
        }

        void Update()
        {
            if (code.Length == 0) return;
            if (Time.realtimeSinceStartup > until) { code = ""; return; }
            if (!OnlineService.HasChosenLogin) return;               // a new player logs in first, then joins

            var popup = Popup();
            if (popup == null || popup.Joining) return;
            int screen = popup.Router.Current;
            if (screen < 0 || screen == SplashScreenIndex || screen == WelcomeScreenIndex) return;

            string join = code;
            code = "";
            if (RoomService.InRoom && RoomService.Code == join)      // my own link, or the room I am already in
            {
                if (screen != RoomScreenIndex) popup.Router.Show(RoomScreenIndex);
                return;
            }
            popup.JoinByLink(join);
        }
    }
}
