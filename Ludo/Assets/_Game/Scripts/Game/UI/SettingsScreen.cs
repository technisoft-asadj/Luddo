using UnityEngine;
using UnityEngine.UI;
using Ludo.Services;

namespace Ludo.Game
{
    /// <summary>Connects the settings controls to the saved GameSettings. Changing a control saves it immediately,
    /// and the audio system reacts at once (music volume follows the slider while you drag it).</summary>
    public sealed class SettingsScreen : MonoBehaviour
    {
        [SerializeField] Slider music;
        [SerializeField] Slider sfx;
        [SerializeField] Toggle vibration;
        [SerializeField] Button privacyButton;      // "Privacy settings": only shown in regions where the law requires it

        float lastSfxPreview;
        Toggle reminder;

        void Awake()
        {
            music.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
            sfx.onValueChanged.AddListener(OnSfxChanged);
            vibration.onValueChanged.AddListener(OnVibrationChanged);
            privacyButton.onClick.AddListener(() => AdsService.ShowPrivacyOptions(null));
            AddReminderRow();
            AddLanguageRow();
        }

        /// <summary>"Language" under the reminder: the label of a copied row and a button that steps through the languages.</summary>
        void AddLanguageRow()
        {
            const float step = 110f;
            var row = (RectTransform)reminder.transform.parent;
            var panel = (RectTransform)row.parent;
            var copy = Instantiate(row.gameObject, panel).GetComponent<RectTransform>();
            copy.name = "LanguageRow";
            copy.anchoredPosition = row.anchoredPosition + new Vector2(0f, -step);
            copy.Find("Label").GetComponent<TMPro.TMP_Text>().text = "Language";
            var toggle = copy.GetComponentInChildren<Toggle>(true);
            toggle.gameObject.SetActive(false);

            var button = Instantiate(privacyButton.gameObject, copy).GetComponent<Button>();
            button.gameObject.SetActive(true);
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-24f, 0f);
            rt.sizeDelta = new Vector2(330f, 92f);
            var icon = button.transform.Find("Icon");
            if (icon != null) icon.gameObject.SetActive(false);
            var name = button.GetComponentInChildren<TMPro.TMP_Text>(true);
            name.alignment = TMPro.TextAlignmentOptions.Center;
            var box = name.rectTransform;
            box.anchorMin = Vector2.zero; box.anchorMax = Vector2.one;
            box.offsetMin = box.offsetMax = Vector2.zero;
            name.text = LanguageLabel();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() =>
            {
                Localizer.Language = (Localizer.Language + 1) % Ludo.Core.Translator.LanguageNames.Length;
                name.text = LanguageLabel();
            });

            panel.sizeDelta += new Vector2(0f, step);
            var column = (RectTransform)privacyButton.transform.parent;
            column.anchoredPosition += new Vector2(0f, -step);
            var stack = column.GetComponent<VerticalLayoutGroup>();
            if (stack != null) stack.spacing = 14f;
            foreach (RectTransform child in column) child.sizeDelta = new Vector2(child.sizeDelta.x, 112f);
        }

        /// <summary>The language's own name. (The Editor cannot draw those scripts, so it shows the English word there.)</summary>
        static string LanguageLabel()
        {
            if (Application.platform == RuntimePlatform.Android) return Ludo.Core.Translator.LanguageNames[Localizer.Language];
            return new[] { "English", "Urdu", "Hindi", "Arabic", "Bengali" }[Localizer.Language];
        }

        /// <summary>"Daily reminder" under Vibration: a copy of that row, with the panel and the buttons below moved to fit.</summary>
        void AddReminderRow()
        {
            const float step = 110f;
            var row = (RectTransform)vibration.transform.parent;
            var panel = (RectTransform)row.parent;
            var copy = Instantiate(row.gameObject, panel).GetComponent<RectTransform>();
            copy.name = "ReminderRow";
            copy.anchoredPosition = row.anchoredPosition + new Vector2(0f, -step);
            copy.Find("Label").GetComponent<TMPro.TMP_Text>().text = "Daily reminder";
            reminder = copy.GetComponentInChildren<Toggle>();
            reminder.onValueChanged = new Toggle.ToggleEvent();
            reminder.onValueChanged.AddListener(on => GameSettings.Reminder = on);
            panel.sizeDelta += new Vector2(0f, step);

            var column = (RectTransform)privacyButton.transform.parent;
            column.anchoredPosition += new Vector2(0f, -step);
            var stack = column.GetComponent<VerticalLayoutGroup>();
            if (stack != null) stack.spacing = 18f;                      // five buttons must still fit a 16:9 phone
            foreach (RectTransform child in column) child.sizeDelta = new Vector2(child.sizeDelta.x, 126f);
        }

        void OnEnable()
        {
            privacyButton.gameObject.SetActive(AdsService.PrivacyOptionsRequired);
            // show the saved values without triggering the "changed" callbacks
            music.SetValueWithoutNotify(GameSettings.MusicVolume);
            sfx.SetValueWithoutNotify(GameSettings.SfxVolume);
            vibration.SetIsOnWithoutNotify(GameSettings.Vibration);
            reminder.SetIsOnWithoutNotify(GameSettings.Reminder);
        }

        void OnSfxChanged(float value)
        {
            GameSettings.SfxVolume = value;
            // let the player HEAR the new level, but not on every pixel of the drag
            if (Time.unscaledTime - lastSfxPreview < 0.15f) return;
            lastSfxPreview = Time.unscaledTime;
            AudioService.Play(SfxId.Click);
        }

        void OnVibrationChanged(bool on)
        {
            GameSettings.Vibration = on;
            if (on) Haptics.Pulse(40);     // feel it straight away
        }
    }
}
