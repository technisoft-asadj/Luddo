using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Ludo.Core;

namespace Ludo.Game
{
    /// <summary>
    /// The chosen language. The texts themselves stay English in the game (code can still compare them); when a translation
    /// exists, the phone draws it as a picture over the English line (see NativeText). Android only: elsewhere English stays.
    /// </summary>
    public sealed class Localizer : MonoBehaviour
    {
        const string Key = "ludo.language";
        static Translator translator;
        static int language = -1;

        public static int Language
        {
            get => language >= 0 ? language : language = Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, Translator.LanguageNames.Length - 1);
            set
            {
                language = Mathf.Clamp(value, 0, Translator.LanguageNames.Length - 1);
                PlayerPrefs.SetInt(Key, language);
                PlayerPrefs.Save();
                Version++;
            }
        }

        /// <summary>Goes up when the language changes, so every line is drawn again.</summary>
        public static int Version { get; private set; }

        public static Translator Table
        {
            get
            {
                if (translator != null) return translator;
                var asset = Resources.Load<TextAsset>("translations");
                return translator = new Translator(asset != null ? asset.text : "");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { translator = null; language = -1; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (Application.platform != RuntimePlatform.Android) return;
            var go = new GameObject("Localizer");
            DontDestroyOnLoad(go);
            go.AddComponent<Localizer>();
        }

        float next;

        /// <summary>Every label gets a watcher, also the ones made while the game runs.</summary>
        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.3f;
            foreach (var label in FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (label.GetComponent<NativeText>() == null) label.gameObject.AddComponent<NativeText>();
        }
    }

    /// <summary>Draws one label's translation with Android's text engine and hides the English letters underneath.</summary>
    public sealed class NativeText : MonoBehaviour
    {
        const string ChildName = "NativeText";
        const float Taller = 1.4f;              // Hindi, Bengali and Urdu need more height than the Latin box

        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static AndroidJavaClass java;

        TMP_Text label;
        RawImage picture;
        string seen, shown, key;
        int version = -1;
        bool hidden;

        void Awake()
        {
            label = GetComponent<TMP_Text>();
            var copied = transform.Find(ChildName);              // this label was cloned from one already translated
            if (copied != null) Destroy(copied.gameObject);
            label.canvasRenderer.SetAlpha(1f);
        }

        void LateUpdate()
        {
            if (label.text != seen || version != Localizer.Version)
            {
                seen = label.text;
                version = Localizer.Version;
                shown = Wanted(seen);
                key = null;
            }
            if (shown == null || !Draw()) { Restore(); return; }
            label.canvasRenderer.SetAlpha(0f);
            hidden = true;
        }

        string Wanted(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('<') >= 0) return null;          // styled text stays with the game
            var field = GetComponentInParent<TMP_InputField>();
            if (field != null && field.textComponent == label) return null;               // what the player is typing
            return Localizer.Table.Translate(text, Localizer.Language) ?? (Translator.NeedsPhoneText(text) ? text : null);
        }

        void Restore()
        {
            if (!hidden) return;
            hidden = false;
            label.canvasRenderer.SetAlpha(1f);
            if (picture != null) picture.enabled = false;
        }

        bool Draw()
        {
            var canvas = label.canvas;
            if (canvas == null) return false;
            float scale = canvas.rootCanvas.scaleFactor;
            var box = label.rectTransform.rect;
            int width = Mathf.Min(2048, Mathf.RoundToInt(box.width * scale));
            int height = Mathf.Min(2048, Mathf.RoundToInt(box.height * scale * Taller));
            if (width < 8 || height < 8) return false;
            float size = (label.enableAutoSizing ? label.fontSizeMax : label.fontSize) * scale;
            Color32 color = new Color(label.color.r, label.color.g, label.color.b, 1f);
            int align = label.horizontalAlignment == HorizontalAlignmentOptions.Left ? 0 : label.horizontalAlignment == HorizontalAlignmentOptions.Right ? 2 : 1;
            int middle = label.verticalAlignment == VerticalAlignmentOptions.Top ? 0 : label.verticalAlignment == VerticalAlignmentOptions.Bottom ? 2 : 1;
            bool oneLine = box.height < label.fontSize * 2f;

            string wanted = shown + "|" + width + "x" + height + "|" + Mathf.RoundToInt(size) + "|" + color + "|" + align + middle;
            if (wanted != key)
            {
                var texture = Render(wanted, width, height, size, color, align, middle, oneLine);
                if (texture == null) return false;
                if (picture == null) picture = MakePicture();
                picture.texture = texture;
                var rt = picture.rectTransform;
                float extra = box.height * (Taller - 1f) * 0.5f;
                rt.offsetMin = new Vector2(0f, -extra);
                rt.offsetMax = new Vector2(0f, extra);
                key = wanted;
            }
            picture.enabled = true;
            picture.color = new Color(1f, 1f, 1f, label.color.a);
            return true;
        }

        RawImage MakePicture()
        {
            var go = new GameObject(ChildName, typeof(RectTransform), typeof(RawImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            var image = go.GetComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        Texture2D Render(string id, int width, int height, float size, Color32 color, int align, int middle, bool oneLine)
        {
            if (cache.TryGetValue(id, out var ready) && ready != null) return ready;
            try
            {
                if (java == null) java = new AndroidJavaClass("com.devorbit.ludofight.LudoText");
                int argb = unchecked((int)0xFF000000) | (color.r << 16) | (color.g << 8) | color.b;
                bool light = color.r * 0.3f + color.g * 0.6f + color.b * 0.1f > 170f;
                int shadow = light ? unchecked((int)0xB0001440) : 0;
                var argbPixels = java.CallStatic<int[]>("draw", shown, width, height, size, argb, shadow, align, middle, oneLine);
                var pixels = new Color32[width * height];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        int p = argbPixels[(height - 1 - y) * width + x];          // Unity's rows start at the bottom
                        pixels[y * width + x] = new Color32((byte)(p >> 16), (byte)(p >> 8), (byte)p, (byte)(p >> 24));
                    }
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                if (cache.Count > 300) Forget();                                   // countdowns make many small pictures
                cache[id] = texture;
                return texture;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Ludo] Text drawing: " + e.Message);
                return null;
            }
        }

        static void Forget()
        {
            foreach (var texture in cache.Values) if (texture != null) Destroy(texture);
            cache.Clear();
            Localizer.Language = Localizer.Language;                                // makes every label draw again
        }
    }
}
