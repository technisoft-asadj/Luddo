using System.Collections;
using UnityEngine;

namespace Ludo.Game
{
    /// <summary>
    /// The extra feeling of a match, all drawn and synthesised in code: the board shakes and rings burst when a pawn is
    /// captured, and a heartbeat plays while somebody needs one more pawn home. Lives on the game camera.
    /// </summary>
    public sealed class MatchFx : MonoBehaviour
    {
        static MatchFx instance;
        static AudioClip heartbeat;

        Vector3 home;
        float shakeLeft, shakeTime, shakeSize;
        AudioSource beat;

        static MatchFx Get()
        {
            if (instance != null) return instance;
            var cam = Camera.main;
            if (cam == null) return null;
            instance = cam.gameObject.AddComponent<MatchFx>();
            instance.home = cam.transform.position;
            return instance;
        }

        /// <summary>A pawn was just hit at this spot, in the attacker's colour; 'style' is the attacker's capture effect.</summary>
        public static void Hit(Vector3 at, Color color, string style = "rings")
        {
            var fx = Get();
            if (fx == null) return;
            fx.shakeTime = fx.shakeLeft = 0.45f;
            fx.shakeSize = 0.22f;
            fx.StartCoroutine(fx.Ring(at, color, 0f));
            fx.StartCoroutine(fx.Ring(at, Color.white, 0.1f));
            if (style == "stars")
                for (int i = 0; i < 10; i++) fx.StartCoroutine(fx.Bit(at, LookArt.Star, new Color(1f, 0.88f, 0.25f), Around(i, 10, 3.4f), 0f, 0.55f));
            else if (style == "confetti")
                for (int i = 0; i < 22; i++) fx.StartCoroutine(fx.Bit(at, LookArt.Dot, Color.HSVToRGB(i / 22f, 0.75f, 1f), Around(i, 22, Random.Range(2f, 5f)) + Vector2.up * 2.5f, -9f, 0.3f));
            else if (style == "fire")
                for (int i = 0; i < 18; i++) fx.StartCoroutine(fx.Bit(at, LookArt.Dot, Color.Lerp(new Color(1f, 0.2f, 0.05f), new Color(1f, 0.85f, 0.2f), Random.value), Random.insideUnitCircle * 1.6f, 6f, 0.8f));
        }

        static Vector2 Around(int i, int count, float speed)
        {
            float a = Mathf.PI * 2f * i / count;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed;
        }

        /// <summary>One flying piece: 'pull' is how fast its upward speed changes (negative = it falls).</summary>
        IEnumerator Bit(Vector3 at, Sprite art, Color color, Vector2 speed, float pull, float size)
        {
            var go = new GameObject("HitBit");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = art;
            sr.sortingOrder = 1900;
            go.transform.position = at;
            const float seconds = 0.75f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                speed.y += pull * Time.deltaTime;
                go.transform.position += (Vector3)(speed * Time.deltaTime);
                go.transform.localScale = Vector3.one * (size * (1f - 0.5f * k));
                sr.color = new Color(color.r, color.g, color.b, 1f - k * k);
                yield return null;
            }
            Destroy(go);
        }

        public static void Heartbeat(bool on)
        {
            var fx = on ? Get() : instance;
            if (fx == null) return;
            if (on)
            {
                if (fx.beat == null)
                {
                    fx.beat = fx.gameObject.AddComponent<AudioSource>();
                    fx.beat.loop = true;
                    fx.beat.playOnAwake = false;
                    fx.beat.clip = heartbeat != null ? heartbeat : (heartbeat = MakeHeartbeat());
                }
                fx.beat.volume = GameSettings.SfxVolume * 0.7f;
                if (!fx.beat.isPlaying) fx.beat.Play();
            }
            else if (fx.beat != null) fx.beat.Stop();
        }

        void Update()
        {
            if (beat != null && beat.isPlaying) beat.volume = Time.timeScale == 0f ? 0f : GameSettings.SfxVolume * 0.7f;
        }

        void LateUpdate()
        {
            if (shakeLeft <= 0f) return;
            shakeLeft -= Time.unscaledDeltaTime;
            if (shakeLeft <= 0f) { transform.position = home; return; }
            Vector2 offset = Random.insideUnitCircle * (shakeSize * shakeLeft / shakeTime);
            transform.position = home + (Vector3)offset;
        }

        IEnumerator Ring(Vector3 at, Color color, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var go = new GameObject("HitRing");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LookArt.Ring;
            sr.sortingOrder = 90;
            go.transform.position = at;
            const float seconds = 0.5f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 3.2f, 1f - (1f - k) * (1f - k));
                sr.color = new Color(color.r, color.g, color.b, 1f - k);
                yield return null;
            }
            Destroy(go);
        }

        /// <summary>Two low thumps ("lub-dub") and a rest, one beat every 0.85 seconds.</summary>
        static AudioClip MakeHeartbeat()
        {
            const int rate = 22050;
            var data = new float[(int)(rate * 0.85f)];
            Thump(data, rate, 0f, 62f, 0.9f);
            Thump(data, rate, 0.22f, 52f, 0.65f);
            var clip = AudioClip.Create("heartbeat", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void Thump(float[] data, int rate, float start, float hz, float loud)
        {
            int from = (int)(start * rate);
            for (int i = 0; i < rate / 6 && from + i < data.Length; i++)
            {
                float t = i / (float)rate;
                data[from + i] += Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-t * 28f) * Mathf.Min(1f, t * 400f) * loud;
            }
        }

        void OnDestroy() { if (instance == this) instance = null; }
    }
}
