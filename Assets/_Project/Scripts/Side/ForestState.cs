using System;

namespace Ghaith.Side
{
    /// <summary>Resources the player carries in the forest level (seeds, water in the can, life leaves).</summary>
    public static class ForestState
    {
        public static int Seeds;
        public static int Water;
        public static int Helpers; // helper creatures in the jar (ladybugs, earthworms...)
        public static string HelpersIdleHint = "خلّي الدعسوقات لحد ما تلاقي شجرة عليها حشرات ضارة.";
        public static string HelpersEmptyHint = "البرطمان فاضي. جمّع الدعسوقات الحمرا اللي في الطريق.";
        public static int Leaves = 3;
        public static Tool Selected = Tool.Magnifier;

        public static event Action Changed;

        public static void Reset()
        {
            Seeds = 0; Water = 0; Helpers = 0; Leaves = 3; Selected = Tool.Magnifier;
            HelpersIdleHint = "خلّي الدعسوقات لحد ما تلاقي شجرة عليها حشرات ضارة.";
            HelpersEmptyHint = "البرطمان فاضي. جمّع الدعسوقات الحمرا اللي في الطريق.";
            Changed?.Invoke();
        }

        public static void Add(ref int field, int amount)
        {
            field = Math.Max(0, field + amount);
            Changed?.Invoke();
        }

        public static void AddSeeds(int n) { Seeds = Math.Max(0, Seeds + n); Changed?.Invoke(); }
        public static void AddWater(int n) { Water = Math.Max(0, Water + n); Changed?.Invoke(); }
        public static void AddLeaves(int n) { Leaves = Math.Clamp(Leaves + n, 0, 3); Changed?.Invoke(); }
        public static void AddHelpers(int n) { Helpers = Math.Max(0, Helpers + n); Changed?.Invoke(); }
        public static void Select(Tool t) { Selected = t; Changed?.Invoke(); }
    }
}
