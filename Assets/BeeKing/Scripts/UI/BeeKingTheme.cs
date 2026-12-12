using UnityEngine;

namespace BeeKing.UI
{
    public static class BeeKingTheme
    {
        // Art Bible Fixed Palette — Golden Honeycomb & Carved Forest Wood
        public static readonly Color PanelChitin = Hex("#19120B", 0.97f);
        public static readonly Color CardSurface = Hex("#2A1E13", 0.98f);
        public static readonly Color ElevatedSlot = Hex("#3C2C1D", 1f);
        public static readonly Color WaxGoldBorder = Hex("#E2A445", 1f);
        public static readonly Color AccentAmber = Hex("#E89B25", 1f);
        public static readonly Color AccentHover = Hex("#F5B041", 1f);
        public static readonly Color AccentPressed = Hex("#C57B14", 1f);
        public static readonly Color AccentDisabled = Hex("#5A4D3F", 1f);

        public static readonly Color NectarGold = Hex("#F4AE29", 1f);
        public static readonly Color PollenSaffron = Hex("#F7D854", 1f);
        public static readonly Color BeeswaxCream = Hex("#ECD096", 1f);
        public static readonly Color AdaptationJade = Hex("#48C9B0", 1f);
        public static readonly Color MossSafe = Hex("#4E9448", 1f);
        public static readonly Color HazardCrimson = Hex("#E04A34", 1f);
        public static readonly Color RivalOrchid = Hex("#C44582", 1f);
        public static readonly Color TextPrimary = Hex("#FCF6E9", 1f);
        public static readonly Color TextSecondary = Hex("#D1C2A6", 1f);
        public static readonly Color TextMuted = Hex("#92836E", 1f);

        // Phong Cách A · Cổ Tích Gốm Sáp & Rừng Gió — Royal Dialogue & Mood Accents
        public static readonly Color QueenGoldGlow = Hex("#F5C156", 1f);
        public static readonly Color AlertAmberCrimson = Hex("#D9533B", 1f);
        public static readonly Color VictoryHoneySun = Hex("#FFE07D", 1f);
        public static readonly Color WoodDivider = Hex("#E2A445", 0.36f);

        public static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            return c;
        }

        public static void ApplyButtonColors(UnityEngine.UI.Button btn, Color normal, Color highlighted, Color pressed, Color disabled)
        {
            var cb = btn.colors;
            cb.normalColor = normal;
            cb.highlightedColor = highlighted;
            cb.pressedColor = pressed;
            cb.selectedColor = highlighted;
            cb.disabledColor = disabled;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.12f;
            btn.colors = cb;
        }
    }
}
