using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Ludo.Core
{
    /// <summary>
    /// Looks an English line of the screen up in the translation table. Numbers are written {0}, {1} in the table and a player's
    /// name is written *, so "3 of 3 done today" and "Ali's turn" need one line each. Anything not in the table stays English.
    /// </summary>
    public sealed class Translator
    {
        public static readonly string[] LanguageNames = { "English", "اردو", "हिन्दी", "العربية", "বাংলা" };

        static readonly Regex Number = new Regex(@"\d+(,\d{3})*");
        static readonly Regex Spaces = new Regex(@"[ \t]+");

        readonly Dictionary<string, string[]> lines = new Dictionary<string, string[]>();
        readonly List<string> patterns = new List<string>();

        /// <summary>The table: one line per text, "English~Urdu~Hindi~Arabic~Bengali"; lines starting with # are notes.</summary>
        public Translator(string table)
        {
            foreach (var raw in (table ?? "").Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split('~');
                if (parts.Length != LanguageNames.Length) continue;
                lines[parts[0]] = parts;
                if (parts[0].IndexOf('*') >= 0) patterns.Add(parts[0]);
            }
        }

        /// <summary>The line in language 1..4, or null when it stays as it is.</summary>
        public string Translate(string text, int language)
        {
            if (language <= 0 || language >= LanguageNames.Length || string.IsNullOrEmpty(text)) return null;
            var whole = One(text, language);
            if (whole != null || text.IndexOf('\n') < 0) return whole;
            var split = text.Split('\n');
            bool any = false;
            for (int i = 0; i < split.Length; i++)
            {
                var translated = One(split[i], language);
                if (translated == null) continue;
                split[i] = translated;
                any = true;
            }
            return any ? string.Join("\n", split) : null;
        }

        string One(string text, int language)
        {
            var key = Spaces.Replace(text, " ").Trim();
            if (key.Length == 0) return null;
            if (lines.TryGetValue(key, out var found)) return found[language];

            var numbers = new List<string>();
            var shape = Number.Replace(key, m => { numbers.Add(m.Value); return "{" + (numbers.Count - 1) + "}"; });
            if (numbers.Count > 0 && lines.TryGetValue(shape, out found))
            {
                var result = found[language];
                for (int i = 0; i < numbers.Count; i++) result = result.Replace("{" + i + "}", numbers[i]);
                return result;
            }

            foreach (var pattern in patterns)
            {
                int star = pattern.IndexOf('*');
                string head = pattern.Substring(0, star), tail = pattern.Substring(star + 1);
                if (key.Length <= head.Length + tail.Length || !key.StartsWith(head, StringComparison.Ordinal) || !key.EndsWith(tail, StringComparison.Ordinal)) continue;
                var name = key.Substring(head.Length, key.Length - head.Length - tail.Length);
                return lines[pattern][language].Replace("*", name);
            }
            return null;
        }

        /// <summary>Arabic, Urdu, Hindi or Bengali letters: the game's own text system cannot join them, the phone's can.</summary>
        public static bool NeedsPhoneText(string text)
        {
            if (text == null) return false;
            foreach (char c in text)
                if ((c >= '\u0600' && c <= '\u06FF') || (c >= '\u0750' && c <= '\u077F') || (c >= '\u0900' && c <= '\u09FF')) return true;
            return false;
        }
    }
}
