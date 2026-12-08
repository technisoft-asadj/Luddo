using System;

namespace Ludo.Core
{
    /// <summary>
    /// The link a host shares so a friend joins their room with one tap. Two forms are understood:
    /// the web address (what is shared - chat apps make it tappable) and the game's own ludofight:// address (what the
    /// web page uses to open the game). LudoRoomLinks.androidlib lists the same host and path.
    /// </summary>
    public static class RoomLink
    {
        public const string WebBase = "https://technisoft-asadj.github.io/ludofight/join/";
        const string AppBase = "ludofight://join";

        public static string For(string code) => WebBase + "?c=" + code;

        /// <summary>The room code in a link that opened the game. False for any other address (e.g. a login redirect).</summary>
        public static bool TryParse(string url, out string code)
        {
            code = "";
            if (string.IsNullOrEmpty(url)) return false;
            int query = url.IndexOf('?');
            if (query < 0) return false;
            string address = url.Substring(0, query).TrimEnd('/');
            if (!string.Equals(address, WebBase.TrimEnd('/'), StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(address, AppBase, StringComparison.OrdinalIgnoreCase)) return false;

            foreach (string part in url.Substring(query + 1).Split('&', '#'))
            {
                if (!part.StartsWith("c=", StringComparison.Ordinal)) continue;
                string value = part.Substring(2).ToUpperInvariant();
                if (value.Length < 4 || value.Length > 12) return false;
                foreach (char c in value)
                    if (!(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9')) return false;
                code = value;
                return true;
            }
            return false;
        }
    }
}
