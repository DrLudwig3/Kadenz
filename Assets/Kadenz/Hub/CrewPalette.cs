using Kadenz.Core;
using UnityEngine;

namespace Kadenz.Hub
{
    /// <summary>Placeholder colours: one per player slot, one per role zone.</summary>
    public static class CrewPalette
    {
        private static readonly Color[] SlotColors =
        {
            new Color(0.93f, 0.27f, 0.25f), // red
            new Color(0.20f, 0.55f, 0.95f), // blue
            new Color(0.30f, 0.80f, 0.35f), // green
            new Color(0.97f, 0.80f, 0.20f), // yellow
        };

        public static readonly Color ZoneFree = new Color(0.35f, 0.33f, 0.30f);

        public static Color ForSlot(int slot) => slot < 0 ? Color.grey : SlotColors[slot % SlotColors.Length];

        public static string NameForSlot(int slot) => slot < 0 ? "?" : $"P{slot + 1}";

        public static Color ForRole(Role role) =>
            role == Role.Pilot ? new Color(0.35f, 0.85f, 0.95f) : new Color(0.95f, 0.55f, 0.15f);

        public static string LabelForRole(Role role) => role == Role.Pilot ? "PILOT" : "ENGINEER";
    }
}
