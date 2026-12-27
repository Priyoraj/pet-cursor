using System.Collections.Generic;

namespace PetCursor
{
    /// <summary>The personality card of each pet. Energy matches how fast it really runs after you.</summary>
    sealed class Traits
    {
        public string Loves, Hates; public int Energy, Appetite, Cuddles, Mischief;

        static Traits T(int energy, int appetite, int cuddles, int mischief, string loves, string hates) { Traits t = new Traits(); t.Energy = energy; t.Appetite = appetite; t.Cuddles = cuddles; t.Mischief = mischief; t.Loves = loves; t.Hates = hates; return t; }
        static readonly Dictionary<string, Traits> all = new Dictionary<string, Traits> {
            { "midnight", T(3, 2, 2, 4, "Sitting in boxes", "Closed doors") },
            { "marmalade", T(2, 5, 5, 2, "Lunch", "The word \"diet\"") },
            { "latte", T(3, 2, 1, 3, "Mirrors", "Being picked up") },
            { "biscuit", T(5, 4, 5, 1, "You", "You leaving the room") },
            { "waffle", T(4, 4, 3, 3, "Giving orders", "Stairs") },
            { "domino", T(5, 3, 3, 4, "Open fields", "Sitting still") },
            { "koda", T(4, 3, 3, 5, "Snow and an audience", "Bath time") },
            { "mochi", T(3, 3, 4, 1, "Quiet corners", "Vacuum cleaners") },
            { "cocoa", T(1, 3, 5, 1, "Warm blankets", "Mornings") },
            { "bao", T(1, 5, 3, 1, "Bamboo, all of it", "Hurrying") },
            { "teddy", T(3, 3, 5, 1, "Long hugs", "The washing machine") },
            { "gumdrop", T(1, 2, 5, 1, "Sturdy trees", "Being awake") },
            { "maple", T(4, 3, 2, 5, "Other people's snacks", "Getting caught") },
            { "peanut", T(5, 5, 2, 3, "Hiding food", "Forgetting where") },
            { "truffle", T(4, 4, 4, 3, "Puddles", "Clean floors") } };
        public static Traits Of(Species s) { return all[s.Id]; }
    }
}
