using System;

namespace Ludo.Core
{
    /// <summary>The kinds of collectable, in the order they are written in a look string.</summary>
    public enum LookKind { Capture = 0, Dance = 1, Pawn = 2, Board = 3, Frame = 4 }

    public readonly struct LookItem
    {
        public readonly LookKind Kind;
        public readonly string Id;
        public readonly string Name;
        public readonly int Price;      // coins earned by playing; 0 = everybody has it
        public LookItem(LookKind kind, string id, string name, int price) { Kind = kind; Id = id; Name = name; Price = price; }
    }

    /// <summary>
    /// The collectables beyond the dice. Like the dice designs they are only pictures: nothing here touches the rules.
    /// What a player wears travels as one short string ("stars,jump,crown,night,gold"); anything unknown means the default,
    /// so phones with different versions can still play together.
    /// </summary>
    public static class Looks
    {
        public const int Kinds = 5;

        public static readonly string[] KindNames = { "Capture", "Dance", "Pawns", "Board", "Frame" };

        public static readonly LookItem[] All =
        {
            new LookItem(LookKind.Capture, "rings",    "Shock Rings", 0),
            new LookItem(LookKind.Capture, "stars",    "Star Burst",  400),
            new LookItem(LookKind.Capture, "confetti", "Confetti",    600),
            new LookItem(LookKind.Capture, "fire",     "Fireball",    800),
            new LookItem(LookKind.Dance,   "jump",     "Happy Jump",  0),
            new LookItem(LookKind.Dance,   "spin",     "Spin",        500),
            new LookItem(LookKind.Dance,   "wave",     "Wave",        700),
            new LookItem(LookKind.Pawn,    "plain",    "Plain",       0),
            new LookItem(LookKind.Pawn,    "star",     "Star",        500),
            new LookItem(LookKind.Pawn,    "halo",     "Halo",        700),
            new LookItem(LookKind.Pawn,    "crown",    "Crown",       1200),
            new LookItem(LookKind.Board,   "classic",  "Classic",     0),
            new LookItem(LookKind.Board,   "night",    "Night",       800),
            new LookItem(LookKind.Board,   "candy",    "Candy",       800),
            new LookItem(LookKind.Board,   "wood",     "Wood",        800),
            new LookItem(LookKind.Frame,   "none",     "No Frame",    0),
            new LookItem(LookKind.Frame,   "ice",      "Ice",         500),
            new LookItem(LookKind.Frame,   "fire",     "Fire",        700),
            new LookItem(LookKind.Frame,   "gold",     "Gold",        1000)
        };

        public static string DefaultOf(LookKind kind)
        {
            foreach (var item in All) if (item.Kind == kind) return item.Id;
            return "";
        }

        public static bool TryGet(LookKind kind, string id, out LookItem found)
        {
            foreach (var item in All)
                if (item.Kind == kind && item.Id == id) { found = item; return true; }
            found = default;
            return false;
        }

        /// <summary>What this look string wears of one kind (the default when it says nothing usable).</summary>
        public static string Worn(string look, LookKind kind)
        {
            var parts = (look ?? "").Split(',');
            int i = (int)kind;
            return i < parts.Length && TryGet(kind, parts[i], out _) ? parts[i] : DefaultOf(kind);
        }

        public static string Wear(string look, LookKind kind, string id)
        {
            var parts = new string[Kinds];
            for (int i = 0; i < Kinds; i++) parts[i] = Worn(look, (LookKind)i);
            if (TryGet(kind, id, out _)) parts[(int)kind] = id;
            return string.Join(",", parts);
        }

        static string Key(LookKind kind, string id) => (int)kind + "." + id;

        public static bool IsOwned(string owned, LookKind kind, string id) =>
            TryGet(kind, id, out var item) && (item.Price == 0 || DiceSkins.Contains(owned, Key(kind, id)));

        public static string Add(string owned, LookKind kind, string id)
        {
            if (!TryGet(kind, id, out _) || IsOwned(owned, kind, id)) return owned ?? "";
            return string.IsNullOrEmpty(owned) ? Key(kind, id) : owned + "," + Key(kind, id);
        }
    }
}
