namespace Ludo.Core
{
    /// <summary>A picture one player can throw at another in an online match, and what it costs in coins (0 = free).</summary>
    public readonly struct Reaction
    {
        public readonly int Emoji;
        public readonly int Cost;
        public readonly bool Throwable;      // a thing (tomato, slipper...) with its own picture in Resources/Throw
        public Reaction(int emoji, int cost, bool throwable = false) { Emoji = emoji; Cost = cost; Throwable = throwable; }
    }

    public static class Reactions
    {
        /// <summary>The order is part of the network message: add new ones at the end only.</summary>
        public static readonly Reaction[] All =
        {
            new Reaction(0x1F602, 0),      // laughing
            new Reaction(0x1F44F, 0),      // clapping
            new Reaction(0x1F62D, 0),      // crying
            new Reaction(0x2764, 20),      // heart
            new Reaction(0x1F525, 20),     // fire
            new Reaction(0x1F451, 50),     // crown
            new Reaction(0x1F345, 0, true),    // tomato
            new Reaction(0x1F95A, 10, true),   // egg
            new Reaction(0x1FA74, 20, true),   // slipper
            new Reaction(0x1F339, 20, true),   // rose
            new Reaction(0x1F375, 10, true)    // cup of tea
        };

        public static bool IsValid(int index) => index >= 0 && index < All.Length;

        /// <summary>May this player pay for it? The coin table entry stays untouched.</summary>
        public static bool CanAfford(int index, int coins, int tableFee) => IsValid(index) && (All[index].Cost == 0 || coins - tableFee >= All[index].Cost);
    }
}
