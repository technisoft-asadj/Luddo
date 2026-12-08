using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Ludo.Game;

namespace Ludo.Online
{
    /// <summary>
    /// The "Ahmad invited you to play" pop-up (Join / Later), shown on whatever menu screen you are looking at. A tapped
    /// room link uses the same pop-up and joins at once.
    /// The pop-up starts hidden, so this component does not run until it is shown: RoomLinkWatcher, which is always alive,
    /// hands it the invites and links.
    /// </summary>
    public sealed class InviteListener : MonoBehaviour
    {
        const int HomeScreen = 1;

        [SerializeField] ScreenRouter router;
        [SerializeField] int roomScreen = 9;
        [SerializeField] GameObject modal;
        [SerializeField] TMP_Text messageText;
        [SerializeField] Image avatar;

        RoomInvite pending;
        bool joining;

        public ScreenRouter Router => router;
        public bool Joining => joining;

        public void Offer(RoomInvite invite, string fromUserId)
        {
            if (SafetyService.IsBlocked(fromUserId)) return;         // blocked people cannot bother you
            if (RoomService.InRoom || joining) return;               // already busy
            pending = invite;
            messageText.text = (string.IsNullOrEmpty(invite.fromName) ? "A friend" : invite.fromName) + " invited you to play!";
            ShowPicture(true);
            avatar.sprite = AvatarLibrary.Get(invite.fromAvatar);
            modal.SetActive(true);
        }

        /// <summary>The player tapped a room link: that already says "join", so there is nothing to ask.</summary>
        public void JoinByLink(string code)
        {
            if (joining) return;
            pending = new RoomInvite { code = code };
            messageText.text = "Joining...";
            ShowPicture(false);                                       // a link does not say who sent it
            modal.SetActive(true);
            Join();
        }

        void ShowPicture(bool on) => avatar.transform.parent.gameObject.SetActive(on);

        public void Later() => modal.SetActive(false);

        public async void Join()
        {
            if (pending == null || joining) return;
            joining = true;
            messageText.text = "Joining...";
            string code = pending.code;

            if (!OnlineService.IsReady && !await OnlineService.ConnectAsync()) { Failed(OnlineService.LastError); return; }
            if (this == null) { joining = false; return; }
            if (RoomService.InRoom)                                   // another room was open: leave it first
            {
                router.ResetTo(HomeScreen);
                await RoomService.LeaveAsync();
                await VoiceService.LeaveAsync();
            }
            bool ok = await RoomService.JoinByCodeAsync(code);
            if (this == null) { joining = false; return; }
            if (!ok) { Failed("That room is not available any more."); return; }

            joining = false;
            modal.SetActive(false);
            _ = SocialService.StartAsync();
            router.Show(roomScreen);
        }

        void Failed(string message)
        {
            joining = false;
            if (this != null) messageText.text = message;
        }
    }
}
