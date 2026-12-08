using UnityEngine;
using Ludo.AI;
using Ludo.Core;

namespace Ludo.Game
{
    /// <summary>Where this phone stands in the knockout cup. Win moves on, a loss starts again from the quarter-final.</summary>
    public static class KnockoutLog
    {
        const string RoundKey = "ludo.knockout.round";
        const string PrizeKey = "ludo.knockout.prize";

        public static int Round => Mathf.Clamp(PlayerPrefs.GetInt(RoundKey, 0), 0, Knockout.Rounds - 1);

        public static bool PrizeWaiting
        {
            get => PlayerPrefs.GetInt(PrizeKey, 0) == 1;
            set { PlayerPrefs.SetInt(PrizeKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static void Finished(bool won)
        {
            int next = won ? Round + 1 : 0;
            if (next >= Knockout.Rounds) { next = 0; PrizeWaiting = true; }
            PlayerPrefs.SetInt(RoundKey, next);
            PlayerPrefs.Save();
        }

        /// <summary>Start the next round: one computer, harder every time.</summary>
        public static void Play()
        {
            var level = Round == 0 ? AiDifficulty.Easy : Round == 1 ? AiDifficulty.Medium : AiDifficulty.Hard;
            GameSession.Mode = GameMode.Classic;
            GameSession.ConfigureVsAi(1, level);
            GameSession.Knockout = true;
            SceneLoader.Load(SceneLoader.Game);
        }

        /// <summary>The Two-Pawn Weekend game: two pawns each, against three computers.</summary>
        public static void PlayTwoPawns()
        {
            GameSession.Mode = GameMode.Classic;
            GameSession.ConfigureVsAi(3, AiDifficulty.Medium);
            GameSession.TwoPawns = true;
            SceneLoader.Load(SceneLoader.Game);
        }
    }
}
