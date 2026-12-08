using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Ludo.Core;
using Ludo.Game;

namespace Ludo.Online
{
    /// <summary>
    /// Flying reactions in an online match: the emoji button on the right opens faces and things to throw, a hit shakes the
    /// badge, and one tap throws back. "Mute reactions" hides everybody else's. Built entirely in code when a match opens.
    /// </summary>
    public sealed class ReactionLayer : MonoBehaviour
    {
        const string MutedKey = "ludo.reactions.muted";
        const int Laugh = 0, Cry = 2, Tomato = 6;     // places in Reactions.All

        public static bool Muted
        {
            get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
            set { PlayerPrefs.SetInt(MutedKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        GameController controller;
        GameHud hud;
        TMP_SpriteAsset emojis;
        MatchLink link;
        RectTransform canvas;
        GameObject tray;
        TMP_Text trayNote;
        GameObject quick;
        string target = "";
        readonly List<KeyValuePair<string, string>> targets = new List<KeyValuePair<string, string>>();   // online ID, name
        readonly Dictionary<string, Image> chips = new Dictionary<string, Image>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
            GameSession.ShareText = text => NativeShare.Text("Ludo Fight", text + "\nPlay with me: " + ShareApp.StoreUrl);
        }

        static void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Game" && GameSession.IsOnline) new GameObject("ReactionLayer").AddComponent<ReactionLayer>();
        }

        void Start()
        {
            controller = FindFirstObjectByType<GameController>();
            hud = FindFirstObjectByType<GameHud>();
            var chat = FindFirstObjectByType<ChatPanel>(FindObjectsInactive.Include);
            emojis = chat != null ? chat.EmojiSprites : null;
            link = MatchLink.Current;
            if (controller == null || hud == null || emojis == null || link == null) { Destroy(gameObject); return; }

            var go = new GameObject("ReactionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 40;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            canvas = (RectTransform)go.transform;

            link.ReactionReceived += OnReaction;
            GameSession.Captured = OnCaptured;
            BuildButton();
            StartCoroutine(Flames());
        }

        /// <summary>A flame and the number of wins on the badge of everybody who is on a run.</summary>
        IEnumerator Flames()
        {
            var recorder = GameSession.Settler as MatchRecorder;
            if (recorder == null) yield break;
            var shown = new Dictionary<string, TMP_Text>();
            var wait = new WaitForSecondsRealtime(0.5f);
            while (true)
            {
                var cam = Camera.main;
                foreach (var pair in recorder.Streaks)
                {
                    if (pair.Value < StreakRules.FlameFrom || cam == null) continue;
                    int seat = controller.SeatOfOnlineId(pair.Key);
                    if (seat < 0 || !hud.TryGetBadgeRect(seat, out Rect badge)) continue;
                    if (!shown.TryGetValue(pair.Key, out var flame))
                    {
                        flame = Label(canvas, "Flame", 48f, Vector2.zero, new Vector2(140f, 60f));
                        flame.spriteAsset = emojis;
                        flame.text = ChatEmoji.ToRichText(ChatEmoji.Text(0x1F525)) + pair.Value;
                        shown[pair.Key] = flame;
                    }
                    flame.rectTransform.position = cam.WorldToScreenPoint(new Vector3(badge.xMin, badge.yMax, 0f));
                }
                yield return wait;
            }
        }

        void OnDestroy()
        {
            if (link != null) link.ReactionReceived -= OnReaction;
            GameSession.Captured = null;
        }

        // ---------- sending ----------

        string MyId => OnlineService.PlayerId;

        /// <summary>Sends it and takes the coins. False when it could not be sent.</summary>
        bool Send(string target, int index)
        {
            if (!Reactions.CanAfford(index, StatsService.Mine.coins, RoomService.EntryFee))
            {
                Say("Not enough coins for that one.");
                return false;
            }
            if (!link.SendReaction(target, index)) { Say("One moment..."); return false; }
            Pay(Reactions.All[index].Cost);
            return true;
        }

        static async void Pay(int cost)
        {
            if (cost > 0) await StatsService.SpendAsync(cost);
        }

        /// <summary>In the tray when it is open, otherwise a short line over the board.</summary>
        void Say(string text)
        {
            if (tray != null) { trayNote.text = text; return; }
            var line = Label(canvas, "Say", 40f, new Vector2(0f, -120f), new Vector2(1000f, 60f));
            line.text = text;
            Destroy(line.gameObject, 1.5f);
        }

        // ---------- the emoji button and its tray ----------

        void BuildButton()
        {
            var button = hud.AddSideButton();
            if (button == null) return;
            var box = (RectTransform)button.transform;
            float size = Mathf.Min(box.rect.width, box.rect.height);
            Picture(box, 0, size > 1f ? size * 0.7f : 80f);
            button.onClick.AddListener(() =>
            {
                AudioService.Play(SfxId.Click);
                if (tray != null) CloseTray(); else OpenTray();
            });
        }

        /// <summary>Everybody at the table a reaction can be thrown at.</summary>
        void FindTargets()
        {
            controller.GetOtherPlayers(MyId, targets);
            if (targets.FindIndex(t => t.Key == target) < 0) target = targets.Count > 0 ? targets[0].Key : "";
        }

        void OpenTray()
        {
            FindTargets();
            if (targets.Count == 0) { Say("Nobody to send to."); return; }
            ClearQuick();

            var shade = NewRect("Tray", canvas);                                  // a tap outside the box closes it
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            Fill(shade, new Color(0f, 0f, 0f, 0.35f));
            shade.gameObject.AddComponent<Button>().onClick.AddListener(CloseTray);
            tray = shade.gameObject;

            var box = NewRect("Box", shade);
            box.sizeDelta = new Vector2(1020f, 700f);
            Fill(box, new Color(0.04f, 0.1f, 0.3f, 0.97f));

            trayNote = Label(box, "Note", 40f, new Vector2(0f, 300f), new Vector2(960f, 55f));
            trayNote.text = "Send a reaction";

            chips.Clear();
            float width = Mathf.Min(320f, 960f / targets.Count);
            for (int i = 0; i < targets.Count; i++)
            {
                string id = targets[i].Key;
                var chip = NewRect("Target" + i, box);
                chip.anchoredPosition = new Vector2((i - (targets.Count - 1) / 2f) * width, 215f);
                chip.sizeDelta = new Vector2(width - 16f, 80f);
                var back = Fill(chip, Color.white);
                var name = Label(chip, "Name", 36f, Vector2.zero, new Vector2(width - 36f, 70f));
                name.text = targets[i].Value;
                name.enableAutoSizing = true;
                name.fontSizeMin = 22f;
                name.fontSizeMax = 36f;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.overflowMode = TextOverflowModes.Ellipsis;
                chips[id] = back;
                chip.gameObject.AddComponent<Button>().onClick.AddListener(() => { target = id; PaintChips(); });
            }
            PaintChips();

            int faces = 0, things = 0;
            foreach (var r in Reactions.All) if (r.Throwable) things++; else faces++;
            int face = 0, thing = 0;
            for (int i = 0; i < Reactions.All.Length; i++)
            {
                int index = i;
                var r = Reactions.All[i];
                int column = r.Throwable ? thing++ : face++, count = r.Throwable ? things : faces;
                var at = new Vector2((column - (count - 1) / 2f) * 160f, r.Throwable ? -110f : 80f);
                var button = EmojiButton(box, index, at, 144f);
                button.onClick.AddListener(() => { if (Send(target, index)) CloseTray(); });
                Label(box, "Cost", 30f, at + new Vector2(0f, -94f), new Vector2(150f, 40f)).text = r.Cost > 0 ? r.Cost + "c" : "Free";
            }

            var mute = Label(box, "Mute", 36f, new Vector2(0f, -300f), new Vector2(900f, 60f));
            mute.color = new Color(0.6f, 0.82f, 1f);
            mute.raycastTarget = true;
            mute.text = Muted ? "Reactions are muted - tap to unmute" : "Mute reactions";
            mute.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                Muted = !Muted;
                mute.text = Muted ? "Reactions are muted - tap to unmute" : "Mute reactions";
            });
        }

        void PaintChips()
        {
            foreach (var chip in chips)
                chip.Value.color = chip.Key == target ? new Color(0.1f, 0.62f, 0.3f, 1f) : new Color(1f, 1f, 1f, 0.16f);
        }

        void CloseTray()
        {
            if (tray != null) Destroy(tray);
            tray = null;
        }

        void Update()
        {
            if (hud == null || !hud.PopupOpen) return;                           // pause, result and cards stay clear
            CloseTray();
            ClearQuick();
        }

        // ---------- one tap answers: after a capture, and "throw back" ----------

        void ClearQuick()
        {
            if (quick != null) Destroy(quick);
            quick = null;
        }

        /// <summary>One or two big buttons on the right edge for a few seconds.</summary>
        void Offer(string toId, string caption, float seconds, params int[] indexes)
        {
            if (tray != null || hud.PopupOpen) return;
            ClearQuick();
            var holder = NewRect("Quick", canvas);
            holder.anchorMin = holder.anchorMax = new Vector2(1f, 0.5f);
            holder.anchoredPosition = new Vector2(-115f, 0f);
            quick = holder.gameObject;
            for (int i = 0; i < indexes.Length; i++)
            {
                int index = indexes[i];
                var button = EmojiButton(holder, index, new Vector2(0f, -i * 170f), 160f);
                button.GetComponent<Image>().color = new Color(0.04f, 0.1f, 0.3f, 0.9f);
                button.onClick.AddListener(() => { Send(toId, index); ClearQuick(); });
            }
            if (!string.IsNullOrEmpty(caption))
            {
                var label = Label(holder, "Caption", 34f, new Vector2(-10f, 110f), new Vector2(220f, 50f));
                label.text = caption;
                label.fontStyle = FontStyles.Bold;
                label.outlineWidth = 0.25f;
                label.outlineColor = Color.black;
            }
            Destroy(holder.gameObject, seconds);
        }

        void OnCaptured(bool byMe, string victimId, string byId)
        {
            if (byMe && !string.IsNullOrEmpty(victimId)) Offer(victimId, null, 4f, Laugh);
            else if (victimId == MyId && !string.IsNullOrEmpty(byId) && byId != MyId) Offer(byId, null, 4f, Cry, Tomato);
        }

        // ---------- receiving ----------

        void OnReaction(string fromId, string toId, int index)
        {
            if (!Reactions.IsValid(index)) return;
            if (fromId != MyId && (Muted || SafetyService.IsBlocked(fromId))) return;
            int from = controller.SeatOfOnlineId(fromId), to = controller.SeatOfOnlineId(toId);
            if (from < 0 || to < 0) return;
            if (!hud.TryGetBadgeRect(from, out Rect a) || !hud.TryGetBadgeRect(to, out Rect b)) return;
            StartCoroutine(Fly(index, a.center, b.center, fromId, toId, to));
        }

        IEnumerator Fly(int index, Vector2 fromWorld, Vector2 toWorld, string fromId, string toId, int toSeat)
        {
            var cam = Camera.main;
            var picture = Picture(canvas, index, 150f);
            var fade = picture.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts = false;
            Vector3 start = cam.WorldToScreenPoint(fromWorld), end = cam.WorldToScreenPoint(toWorld);
            const float flight = 0.8f;
            for (float t = 0f; t < flight; t += Time.unscaledDeltaTime)
            {
                float k = t / flight;
                Vector3 at = Vector3.Lerp(start, end, k);
                at.y += Mathf.Sin(k * Mathf.PI) * Screen.height * 0.12f;          // a thrown arc
                picture.position = at;
                picture.localRotation = Quaternion.Euler(0f, 0f, k * 360f);
                yield return null;
            }
            picture.position = end;
            picture.localRotation = Quaternion.identity;

            var reaction = Reactions.All[index];
            AudioService.Play(SoundOf(reaction));
            Haptics.Pulse(toId == MyId ? 90 : 30);
            if (reaction.Throwable) StartCoroutine(Splat(end, SplatColor(reaction.Emoji), picture.GetSiblingIndex()));
            StartCoroutine(Shake(hud.BadgeTransform(toSeat)));
            FromLine(fromId, end);
            if (toId == MyId && fromId != MyId)
            {
                bool again = Reactions.CanAfford(index, StatsService.Mine.coins, RoomService.EntryFee);
                Offer(fromId, "Throw back", 3f, again ? index : Tomato);
            }

            for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)             // it lands, swells and fades
            {
                picture.localScale = Vector3.one * (1f + 0.9f * Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI));
                fade.alpha = t < 0.8f ? 1f : 1f - (t - 0.8f) / 0.3f;
                yield return null;
            }
            Destroy(picture.gameObject);
        }

        /// <summary>"from Ali" under the spot where it landed.</summary>
        void FromLine(string fromId, Vector3 at)
        {
            if (fromId == MyId) return;
            controller.GetOtherPlayers(MyId, targets);
            int i = targets.FindIndex(t => t.Key == fromId);
            if (i < 0) return;
            var line = Label(canvas, "From", 38f, Vector2.zero, new Vector2(420f, 56f));
            line.text = targets[i].Value;
            line.fontStyle = FontStyles.Bold;
            line.outlineWidth = 0.25f;
            line.outlineColor = Color.black;
            float half = 210f * canvas.localScale.x;                              // keep the name on the screen
            line.rectTransform.position = new Vector3(Mathf.Clamp(at.x, half, Screen.width - half), at.y - 110f * canvas.localScale.y, 0f);
            Destroy(line.gameObject, 1.8f);
        }

        /// <summary>Coloured blots behind the thing that was thrown.</summary>
        IEnumerator Splat(Vector3 at, Color color, int sibling)
        {
            var holder = NewRect("Splat", canvas);
            holder.SetSiblingIndex(sibling);
            holder.position = at;
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            for (int i = 0; i < 9; i++)
            {
                var blot = NewRect("Blot", holder);
                float angle = i * 0.8f + Random.value * 0.5f, far = i == 0 ? 0f : Random.Range(55f, 125f);
                blot.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far;
                blot.sizeDelta = Vector2.one * (i == 0 ? 190f : Random.Range(34f, 76f));
                var image = Fill(blot, color);
                image.sprite = Dot();
                image.raycastTarget = false;
            }
            for (float t = 0f; t < 2.2f; t += Time.unscaledDeltaTime)
            {
                holder.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, t / 0.15f);
                group.alpha = t < 1.4f ? 0.9f : 0.9f * (1f - (t - 1.4f) / 0.8f);
                yield return null;
            }
            Destroy(holder.gameObject);
        }

        static Sprite dot;

        static Sprite Dot()
        {
            if (dot != null) return dot;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(size / 2f - d)));
                }
            texture.Apply();
            return dot = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static IEnumerator Shake(RectTransform badge)
        {
            if (badge == null) yield break;
            const float length = 0.5f;
            for (float t = 0f; t < length && badge != null; t += Time.unscaledDeltaTime)
            {
                badge.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 55f) * 8f * (1f - t / length));
                yield return null;
            }
            if (badge != null) badge.localRotation = Quaternion.identity;
        }

        static SfxId SoundOf(Reaction reaction)
        {
            switch (reaction.Emoji)
            {
                case 0x1F345: case 0x1F95A: return SfxId.DiceLand;      // tomato, egg
                case 0x1FA74: return SfxId.Capture;                     // slipper
                case 0x1F339: case 0x1F375: case 0x2764: case 0x1F451: return SfxId.Home;
                default: return SfxId.Click;
            }
        }

        static Color SplatColor(int emoji)
        {
            switch (emoji)
            {
                case 0x1F345: return new Color(0.86f, 0.12f, 0.08f);   // tomato
                case 0x1F95A: return new Color(1f, 0.8f, 0.12f);       // egg yolk
                case 0x1F339: return new Color(1f, 0.45f, 0.65f);      // rose petals
                case 0x1F375: return new Color(0.62f, 0.42f, 0.2f);    // tea
                default: return new Color(0.75f, 0.68f, 0.55f);        // dust
            }
        }

        // ---------- little UI builders ----------

        static RectTransform NewRect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        static Image Fill(RectTransform rt, Color color)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        static TMP_Text Label(Transform parent, string name, float size, Vector2 at, Vector2 box)
        {
            var rt = NewRect(name, parent);
            rt.anchoredPosition = at;
            rt.sizeDelta = box;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>The face or thing of one reaction: a chat emoji, or its own picture from Resources/Throw.</summary>
        RectTransform Picture(Transform parent, int index, float size)
        {
            var reaction = Reactions.All[index];
            if (reaction.Throwable)
            {
                var rt = NewRect("Picture", parent);
                rt.sizeDelta = Vector2.one * (size * 0.82f);
                var image = rt.gameObject.AddComponent<Image>();
                image.sprite = Resources.Load<Sprite>("Throw/emoji_u" + ChatEmoji.Name(reaction.Emoji));
                image.preserveAspect = true;
                image.raycastTarget = false;
                return rt;
            }
            var text = Label(parent, "Picture", size * 0.8f, Vector2.zero, new Vector2(size, size));
            text.spriteAsset = emojis;
            text.text = ChatEmoji.ToRichText(ChatEmoji.Text(reaction.Emoji));
            return text.rectTransform;
        }

        Button EmojiButton(Transform parent, int index, Vector2 at, float size)
        {
            var rt = NewRect("Reaction" + index, parent);
            rt.anchoredPosition = at;
            rt.sizeDelta = new Vector2(size, size);
            Fill(rt, new Color(1f, 1f, 1f, 0.16f));
            Picture(rt, index, size);
            return rt.gameObject.AddComponent<Button>();
        }
    }
}
