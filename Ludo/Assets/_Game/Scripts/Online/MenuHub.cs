using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Ludo.Core;
using Ludo.Game;

namespace Ludo.Online
{
    /// <summary>
    /// What the menu scene gains without rebuilding it: the Daily Missions card on the Events screen and its pop-up, the red
    /// dot on the Events button, the Weekly Cup progress message and the celebration when last week's cup paid a prize.
    /// Every new piece is a copy of an Events card, so it looks like the rest of the game.
    /// </summary>
    public sealed class MenuHub : MonoBehaviour
    {
        const string SeenPoints = "ludo.cup.seen";
        static bool cupCollected;

        EventsScreen events;
        ScreenRouter router;
        Transform template;                      // the Daily Rewards card
        RectTransform missionsCard, weekendCard, leagueCard, knockoutCard;
        GameObject league;
        TMP_Text leagueTable;
        GameObject dot;
        GameObject modal;
        GameObject styles;
        readonly RectTransform[] styleRows = new RectTransform[4];
        readonly Button[] styleTabs = new Button[Looks.Kinds];
        TMP_Text styleNote;
        LookKind styleKind;
        readonly RectTransform[] rows = new RectTransform[Missions.PerDay + 2];     // streak, missions, chest
        bool claiming;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            cupCollected = false;
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
            OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneLoader.Menu && FindFirstObjectByType<MenuHub>() == null) new GameObject("MenuHub").AddComponent<MenuHub>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void HookAdCoins()
        {
            Ludo.Services.AdsService.CanPayCoins = () => StatsService.Loaded;
            Ludo.Services.AdsService.PayCoins = coins => _ = StatsService.AddCoinsAsync(coins);
        }

        /// <summary>The native ad sits in the empty strip between the last card and the bottom bar of the Events screen.</summary>
        void LateUpdate()
        {
            if (knockoutCard == null || !events.gameObject.activeInHierarchy || router.ModalOpen)
            {
                Ludo.Services.AdsService.HideNative();
                return;
            }
            var nav = events.transform.Find("NavBar") as RectTransform;
            if (nav == null) return;
            var canvas = knockoutCard.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            knockoutCard.GetWorldCorners(corners);                                   // 0 = bottom left
            float cardBottom = RectTransformUtility.WorldToScreenPoint(camera, corners[0]).y;
            nav.GetWorldCorners(corners);                                            // 1 = top left
            float navTop = RectTransformUtility.WorldToScreenPoint(camera, corners[1]).y;
            float shadow = 30f * canvas.scaleFactor;                                 // the card's drop shadow hangs below it
            Ludo.Services.AdsService.ShowNative(Screen.height - cardBottom + shadow, Screen.height - navTop);
        }

        void Start()
        {
            events = FindFirstObjectByType<EventsScreen>(FindObjectsInactive.Include);
            router = FindFirstObjectByType<ScreenRouter>();
            template = events != null ? events.transform.Find("CardDaily") : null;
            if (template == null || router == null) { Destroy(gameObject); return; }

            var claim = template.Find("CardDailyAction");           // its white button hid the white "Claim" label
            if (claim != null) Green(claim.GetComponent<Button>());

            missionsCard = Card("CardMissions", events.transform, 0f, new Color(0.1f, 0.62f, 0.58f), () => Open());
            weekendCard = Card("CardWeekend", events.transform, 0f, new Color(0.84f, 0.26f, 0.5f), () => KnockoutLog.PlayTwoPawns());
            leagueCard = Card("CardLeague", events.transform, 0f, new Color(0.18f, 0.46f, 0.86f), () => OpenLeague());
            knockoutCard = Card("CardKnockout", events.transform, 0f, new Color(0.72f, 0.24f, 0.24f), () => PressKnockout());
            StackCards();
            AddEventsDot();
            AddStylesButton();

            StatsService.Changed += Refresh;
            MissionLog.Changed += Refresh;
            Refresh();
            StartCoroutine(Cup());
            StartCoroutine(Invites());
        }

        void OnDestroy()
        {
            StatsService.Changed -= Refresh;
            MissionLog.Changed -= Refresh;
            Ludo.Services.AdsService.HideNative();
        }

        void AddEventsDot()
        {
            foreach (var text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (text.text != "Events" || text.transform.IsChildOf(events.transform)) continue;
                var button = text.GetComponentInParent<Button>(true);
                var source = template.Find("UnreadDot");
                if (button == null || source == null) continue;
                dot = Instantiate(source.gameObject, button.transform);
                var rt = (RectTransform)dot.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-8f, -8f);
                return;
            }
        }

        /// <summary>Seven cards need to sit closer than the three the screen was built with; the closing note makes room.</summary>
        void StackCards()
        {
            string[] names = { "CardDaily", "CardChest", "CardWeeklyCup", "CardMissions", "CardWeekend", "CardLeague", "CardKnockout" };
            for (int i = 0; i < names.Length; i++)
            {
                var card = events.transform.Find(names[i]) as RectTransform;
                if (card == null) continue;
                card.sizeDelta = new Vector2(card.sizeDelta.x, 188f);
                card.anchoredPosition = new Vector2(0f, -228f - i * 204f);
            }
            var note = events.transform.Find("Note");
            if (note != null) note.gameObject.SetActive(false);
        }

        void RefreshEventCards()
        {
            var now = System.DateTime.UtcNow;
            var kind = WeekendEvents.KindOf(now);
            bool on = WeekendEvents.IsWeekend(now);
            string what = kind == WeekendKind.DoubleCoins ? "Quick Match coins x2"
                : kind == WeekendKind.CaptureHunt ? "+" + WeekendEvents.CaptureCoins + " coins per capture"
                : kind == WeekendKind.FeaturedMode ? "Win " + GameSession.ModeName(WeekendEvents.FeaturedModeOf(now)) + ": +" + WeekendEvents.FeaturedCoins
                : "Short games vs computer";
            Write(weekendCard, WeekendEvents.Name(kind), (on ? "ON NOW: " : "Saturday: ") + what,
                on && kind == WeekendKind.TwoPawns ? "Play" : null, true, false);

            Write(leagueCard, "Friends League", "This week's points", "View", true, false);

            bool prize = KnockoutLog.PrizeWaiting;
            Write(knockoutCard, "Knockout Cup", prize ? "You won the cup!" : Knockout.RoundName(KnockoutLog.Round) + " vs computer",
                prize ? "Claim" : "Play", true, prize);
        }

        async void PressKnockout()
        {
            if (!KnockoutLog.PrizeWaiting) { KnockoutLog.Play(); return; }
            if (claiming) return;
            claiming = true;
            int coins = await StatsService.ClaimKnockoutAsync();
            claiming = false;
            if (this == null) return;
            if (coins > 0) AudioService.Play(SfxId.Win);
            Refresh();
            if (StatsService.Loaded) StartCoroutine(Message(coins > 0 ? "Knockout Cup prize: +" + coins + " coins!" : "Today's prize is already yours - play again tomorrow!"));
        }

        public async void OpenLeague()
        {
            if (league == null)
            {
                league = Shade("LeagueModal");
                var area = league.transform.GetChild(0);
                Heading(area, "Friends League", -48f, 130f);
                leagueTable = Heading(area, "", -240f, 1050f);
                leagueTable.fontSize = 46f;
                leagueTable.alignment = TextAlignmentOptions.Top;
                CloseButton(area, "Close", -1360f, league);
            }
            league.transform.SetAsLastSibling();
            league.SetActive(true);
            leagueTable.text = "Loading...";
            string table = await FriendsLeague.LoadAsync();
            if (this != null && leagueTable != null) leagueTable.text = table;
        }

        // ---------- what is on the cards ----------

        static bool CanClaim(Mission[] today, int[] progress, int mask, int i) =>
            i == Missions.ChestBit
                ? Missions.AllClaimed(mask) && !Missions.IsClaimed(mask, i)
                : progress[i] >= today[i].Target && !Missions.IsClaimed(mask, i);

        void Refresh()
        {
            var today = Missions.For(MissionLog.Today);
            var progress = MissionLog.Progress();
            int mask = StatsService.MissionsClaimed;
            int done = 0;
            bool ready = false;
            for (int i = 0; i < Missions.PerDay; i++)
                if (progress[i] >= today[i].Target) done++;
            for (int i = 0; i <= Missions.ChestBit; i++)
                ready |= StatsService.Loaded && CanClaim(today, progress, mask, i);

            Write(missionsCard, "Daily Missions", ready ? "A reward is ready!" : done + " of " + Missions.PerDay + " done today", "View", true, ready);
            if (dot != null) dot.SetActive(ready || KnockoutLog.PrizeWaiting);
            RefreshEventCards();
            if (modal == null) return;

            int run = StatsService.Loaded ? StatsService.Mine.rankedStreak : 0;
            Write(rows[0], "Win Streak: " + run, NextStreak(run), null, false, false);
            for (int i = 0; i < Missions.PerDay; i++)
            {
                bool claimed = Missions.IsClaimed(mask, i);
                Write(rows[i + 1], today[i].Text, progress[i] + " / " + today[i].Target + "   ·   +" + today[i].Coins,
                    claimed ? "Done" : CanClaim(today, progress, mask, i) ? "Claim" : null, !claimed, false);
            }
            bool opened = Missions.IsClaimed(mask, Missions.ChestBit);
            Write(rows[Missions.PerDay + 1], "Bonus Chest", "All three  ·  +" + Missions.ChestCoins,
                opened ? "Done" : CanClaim(today, progress, mask, Missions.ChestBit) ? "Open" : null, !opened, false);
        }

        static string NextStreak(int run)
        {
            int next = run < 3 ? 3 : (run / 5 + 1) * 5;
            int left = next - run;
            return "Ranked: " + left + (left == 1 ? " more win" : " more wins") + " for +" + StreakRules.BonusFor(next);
        }

        static void Write(RectTransform card, string title, string state, string action, bool canPress, bool alert)
        {
            card.Find("Title").GetComponent<TMP_Text>().text = title;
            card.Find("State").GetComponent<TMP_Text>().text = state;
            var button = ActionOf(card);
            button.gameObject.SetActive(action != null);
            if (action != null)
            {
                button.GetComponentInChildren<TMP_Text>(true).text = action;
                button.interactable = canPress;
                var face = button.targetGraphic;
                if (face != null) face.color = new Color(face.color.r, face.color.g, face.color.b, canPress ? 1f : 0.45f);
            }
            var unread = card.Find("UnreadDot");
            if (unread != null) unread.gameObject.SetActive(alert);
        }

        static Button ActionOf(Transform card) => card.Find("CardDailyAction").GetComponent<Button>();

        RectTransform Card(string name, Transform parent, float y, Color color, UnityEngine.Events.UnityAction press)
        {
            var card = (RectTransform)Instantiate(template.gameObject, parent).transform;
            card.name = name;
            card.anchoredPosition = new Vector2(0f, y);
            var face = card.GetComponent<Image>();
            if (face != null) face.color = color;
            var button = ActionOf(card);
            Green(button);
            button.onClick = new Button.ButtonClickedEvent();
            if (press != null) button.onClick.AddListener(press);
            return card;
        }

        /// <summary>The Free Chest card's green button: its white label reads better than the Daily card's white one.</summary>
        void Green(Button button)
        {
            var green = events.transform.Find("CardChest/CardChestAction");
            if (green == null) return;
            var from = green.GetComponent<Image>();
            var to = button.GetComponent<Image>();
            if (from != null && to != null) { to.sprite = from.sprite; to.type = from.type; to.color = new Color(from.color.r, from.color.g, from.color.b); }
        }

        // ---------- the pop-ups ----------

        GameObject Shade(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(events.transform.parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(0f, -400f);            // past the safe area, to the very edges
            rt.offsetMax = new Vector2(0f, 400f);
            go.GetComponent<Image>().color = new Color(0.02f, 0.05f, 0.18f, 0.98f);

            var inner = new GameObject("Inner", typeof(RectTransform));
            var area = (RectTransform)inner.transform;
            area.SetParent(rt, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(0f, 400f);
            area.offsetMax = new Vector2(0f, -400f);
            router.RegisterModal(go);
            return go;
        }

        TMP_Text Heading(Transform parent, string text, float y, float height)
        {
            var title = Instantiate(events.transform.Find("Title").GetComponent<TMP_Text>(), parent);
            title.text = text;
            title.enableAutoSizing = false;
            title.rectTransform.anchoredPosition = new Vector2(0f, y);
            title.rectTransform.sizeDelta = new Vector2(1000f, height);
            return title;
        }

        void CloseButton(Transform parent, string label, float y, GameObject closes)
        {
            var button = Instantiate(ActionOf(template).gameObject, parent).GetComponent<Button>();
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(360f, 110f);
            Green(button);
            button.interactable = true;
            button.GetComponentInChildren<TMP_Text>(true).text = label;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => closes.SetActive(false));
        }

        public void Open()
        {
            if (modal == null)
            {
                modal = Shade("MissionsModal");
                var area = modal.transform.GetChild(0);
                Heading(area, "Daily Missions", -48f, 130f);
                for (int i = 0; i < rows.Length; i++)
                {
                    int claim = i - 1;                          // row 0 is the streak, then missions 0-2, then the chest
                    rows[i] = Card("Row" + i, area, -200f - i * 226f,
                        i == 0 ? new Color(0.9f, 0.4f, 0.2f) : i == rows.Length - 1 ? new Color(0.72f, 0.46f, 0.2f) : new Color(0.28f, 0.34f, 0.8f),
                        i == 0 ? (UnityEngine.Events.UnityAction)null : () => Claim(claim));
                }
                var chest = events.transform.Find("CardChest/IconBadge");
                var calendar = rows[rows.Length - 1].Find("IconBadge");
                if (chest != null && calendar != null)
                {
                    var icon = Instantiate(chest.gameObject, rows[rows.Length - 1]);
                    icon.name = "IconBadge";
                    Destroy(calendar.gameObject);
                }
                CloseButton(area, "Close", -1360f, modal);
            }
            modal.transform.SetAsLastSibling();
            modal.SetActive(true);
            Refresh();
        }

        async void Claim(int index)
        {
            if (claiming) return;
            claiming = true;
            int coins = await StatsService.ClaimMissionAsync(index);
            claiming = false;
            if (this == null) return;
            if (coins > 0) AudioService.Play(SfxId.Win);
            Refresh();
        }

        // ---------- collectables: effects, dances, pawn styles, boards, frames ----------

        /// <summary>The way in sits at the bottom of the "My Dice" pop-up.</summary>
        void AddStylesButton()
        {
            var dice = FindFirstObjectByType<DiceCollectionPanel>(FindObjectsInactive.Include);
            var coins = dice != null ? dice.Panel : null;
            if (coins == null) return;
            var button = Instantiate(ActionOf(template).gameObject, coins).GetComponent<Button>();
            button.name = "StylesButton";
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 40f);
            rt.sizeDelta = new Vector2(620f, 110f);
            Green(button);
            button.interactable = true;
            button.GetComponentInChildren<TMP_Text>(true).text = "Effects & Styles";
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => { dice.Close(); OpenStyles(); });
        }

        public void OpenStyles()
        {
            if (styles == null) BuildStyles();
            styles.transform.SetAsLastSibling();
            styles.SetActive(true);
            ShowStyles(styleKind);
        }

        void BuildStyles()
        {
            styles = Shade("StylesModal");
            var area = styles.transform.GetChild(0);
            Heading(area, "Effects & Styles", -48f, 130f);
            for (int i = 0; i < Looks.Kinds; i++)
            {
                var kind = (LookKind)i;
                var tab = Instantiate(ActionOf(template).gameObject, area).GetComponent<Button>();
                var rt = (RectTransform)tab.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2((i - 2) * 206f, -200f);
                rt.sizeDelta = new Vector2(196f, 100f);
                Green(tab);
                var label = tab.GetComponentInChildren<TMP_Text>(true);
                label.text = Looks.KindNames[i];
                label.enableAutoSizing = true;
                label.fontSizeMax = 36f;
                tab.onClick = new Button.ButtonClickedEvent();
                tab.onClick.AddListener(() => ShowStyles(kind));
                styleTabs[i] = tab;
            }
            for (int i = 0; i < styleRows.Length; i++)
            {
                int row = i;
                styleRows[i] = Card("Style" + i, area, -330f - i * 226f, new Color(0.28f, 0.34f, 0.8f), () => UseStyle(row));
                var badge = styleRows[i].Find("IconBadge");
                var picture = badge != null && badge.childCount > 0 ? badge.GetChild(0).GetComponent<Image>() : null;
                if (picture != null) picture.sprite = LookArt.Star;
            }
            styleNote = Heading(area, "", -1245f, 90f);
            styleNote.fontSize = 38f;
            CloseButton(area, "Close", -1360f, styles);
        }

        LookItem[] ItemsOf(LookKind kind) => System.Array.FindAll(Looks.All, item => item.Kind == kind);

        void ShowStyles(LookKind kind)
        {
            styleKind = kind;
            var items = ItemsOf(kind);
            bool loaded = StatsService.Loaded;
            string owned = loaded ? StatsService.Mine.looksOwned : "";
            for (int i = 0; i < styleTabs.Length; i++)
            {
                var face = styleTabs[i].targetGraphic;
                if (face != null) face.color = new Color(face.color.r, face.color.g, face.color.b, i == (int)kind ? 1f : 0.45f);
            }
            for (int i = 0; i < styleRows.Length; i++)
            {
                styleRows[i].gameObject.SetActive(i < items.Length);
                if (i >= items.Length) continue;
                var item = items[i];
                bool mine = Looks.IsOwned(owned, kind, item.Id);
                bool worn = Looks.Worn(GameSettings.Look, kind) == item.Id;
                Write(styleRows[i], item.Name, worn ? "In use" : mine ? "Yours" : item.Price.ToString("N0") + " coins",
                    worn ? null : mine ? "Use" : "Buy", true, false);
            }
            styleNote.text = loaded ? "Your coins: " + StatsService.Mine.coins.ToString("N0") : "Connecting...";
        }

        async void UseStyle(int row)
        {
            var items = ItemsOf(styleKind);
            if (claiming || row >= items.Length) return;
            claiming = true;
            bool ok = await StatsService.UseLookAsync(styleKind, items[row].Id);
            claiming = false;
            if (this == null) return;
            AudioService.Play(ok ? SfxId.Win : SfxId.Error);
            ShowStyles(styleKind);
            if (!ok && StatsService.Loaded) styleNote.text = "Not enough coins yet - keep playing!";
        }

        // ---------- invitations ----------

        IEnumerator Invites()
        {
            while (!StatsService.Loaded) yield return new WaitForSecondsRealtime(1f);
            var social = SocialService.StartAsync();
            while (!social.IsCompleted) yield return null;
            if (social.IsFaulted || !social.Result) yield break;
            var ids = SocialService.Friends().ConvertAll(f => f.Id);
            var check = StatsService.CheckInvitesAsync(ids);
            while (!check.IsCompleted) yield return null;
            if (!check.IsFaulted && check.Result > 0) yield return Message("Friend invite reward: +" + check.Result + " coins!");
        }

        // ---------- the Weekly Cup: progress and celebration ----------

        IEnumerator Cup()
        {
            while (!StatsService.Loaded) yield return new WaitForSecondsRealtime(1f);
            if (!cupCollected)
            {
                cupCollected = true;
                var collect = CupService.CollectLastWeekAsync();
                while (!collect.IsCompleted) yield return null;
                if (collect.Result > 0) Celebrate(collect.Result);
            }
            int points = StatsService.Mine.weekId == WeeklyCup.WeekId(System.DateTime.UtcNow) ? StatsService.Mine.weeklyPoints : 0;
            if (points <= 0) yield break;
            var standing = CupService.RefreshStandingAsync();
            while (!standing.IsCompleted) yield return null;
            if (standing.Result.Length == 0 || PlayerPrefs.GetInt(SeenPoints, -1) == points) yield break;
            PlayerPrefs.SetInt(SeenPoints, points);                    // only after the points moved: not on every visit
            yield return Message("Weekly Cup: " + standing.Result);
        }

        public void Celebrate(int place)
        {
            var popup = Shade("CupModal");
            var area = popup.transform.GetChild(0);
            Heading(area, "Weekly Cup", -400f, 130f);
            Heading(area, "You finished #" + place + "!", -620f, 130f).color = new Color(1f, 0.84f, 0.2f);
            Heading(area, "+" + CupPrizes.CoinsFor(place).ToString("N0") + " coins" + (place == 1 ? "\nChampion dice unlocked!" : ""), -800f, 220f).fontSize = 60f;
            CloseButton(area, "Great!", -1100f, popup);
            popup.transform.SetAsLastSibling();
            AudioService.Play(SfxId.Win);
        }

        /// <summary>A short line across the top of the menu.</summary>
        IEnumerator Message(string text)
        {
            var pill = new GameObject("CupMessage", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            var rt = (RectTransform)pill.transform;
            rt.SetParent(events.transform.parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -170f);
            rt.sizeDelta = new Vector2(940f, 100f);
            pill.GetComponent<Image>().color = new Color(0.06f, 0.1f, 0.3f, 0.95f);
            pill.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var label = Heading(rt, text, 0f, 100f);
            label.fontSize = 42f;
            label.alignment = TextAlignmentOptions.Center;
            yield return new WaitForSecondsRealtime(4f);
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                pill.GetComponent<CanvasGroup>().alpha = 1f - t / 0.5f;
                yield return null;
            }
            Destroy(pill);
        }
    }
}
