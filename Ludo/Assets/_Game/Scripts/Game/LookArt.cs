using System;
using UnityEngine;

namespace Ludo.Game
{
    /// <summary>The little pictures the collectables need, drawn in code (white, so they can be tinted).</summary>
    public static class LookArt
    {
        const int Size = 128;
        static Sprite ring, star, crown, dot;

        public static Sprite Ring => ring != null ? ring : (ring = Draw((x, y) => 7f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 52f)));

        public static Sprite Dot => dot != null ? dot : (dot = Draw((x, y) => 40f - Mathf.Sqrt(x * x + y * y)));

        public static Sprite Star => star != null ? star : (star = Draw((x, y) =>
        {
            float angle = Mathf.Atan2(x, y);                                     // 0 = straight up
            float step = Mathf.PI * 2f / 5f;
            float t = Mathf.Abs(Mathf.Repeat(angle + step * 0.5f, step) - step * 0.5f) / (step * 0.5f);
            return Mathf.Lerp(60f, 26f, t) - Mathf.Sqrt(x * x + y * y);
        }));

        public static Sprite Crown => crown != null ? crown : (crown = Draw((x, y) =>
        {
            float across = Mathf.Abs(x);
            if (across > 52f || y < -32f) return -1f;
            float peak = Mathf.Abs(Mathf.Repeat(x + 26f, 52f) - 26f) / 26f;      // peaks at the middle and the two ends
            float top = Mathf.Lerp(-2f, 38f, peak > 0.5f ? (peak - 0.5f) * 2f : 0f);
            if (across < 26f) top = Mathf.Lerp(38f, -2f, across / 26f);
            else top = Mathf.Lerp(-2f, 34f, (across - 26f) / 26f);
            return Mathf.Min(top - y, Mathf.Min(52f - across, y + 32f));
        }));

        /// <summary>'inside' gives, for a point measured from the middle, how many pixels inside the shape it is.</summary>
        static Sprite Draw(Func<float, float, float> inside)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float a = Mathf.Clamp01(inside(x + 0.5f - Size / 2f, y + 0.5f - Size / 2f) + 0.5f);
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Color FrameColor(string frame) =>
            frame == "gold" ? new Color(1f, 0.82f, 0.18f) : frame == "ice" ? new Color(0.55f, 0.9f, 1f) : new Color(1f, 0.42f, 0.12f);

        public static Color BoardTint(string theme) =>
            theme == "night" ? new Color(0.62f, 0.66f, 0.86f)
            : theme == "candy" ? new Color(1f, 0.86f, 0.96f)
            : theme == "wood" ? new Color(1f, 0.85f, 0.64f)
            : Color.white;
    }
}
