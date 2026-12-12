using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeeKing.Editor
{
    public static class BeeKingIconGenerator
    {
        public const string OutDir = "Assets/BeeKing/UI/GeneratedIcons";

        static readonly Color ColChitin = Hex("#18130F");
        static readonly Color ColCard = Hex("#261E17");
        static readonly Color ColGold = Hex("#D99B43");
        static readonly Color ColGoldBright = Hex("#F5C451");
        static readonly Color ColNectar = Hex("#F2A922");
        static readonly Color ColPollen = Hex("#F6D44C");
        static readonly Color ColWax = Hex("#E5C384");
        static readonly Color ColJade = Hex("#48C9B0");
        static readonly Color ColCrimson = Hex("#E55039");
        static readonly Color ColOrchid = Hex("#C44582");
        static readonly Color ColMoss = Hex("#6AB04C");
        static readonly Color ColCream = Hex("#FBF5E8");
        static readonly Color ColDark = Hex("#221912");

        static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.white;

        [MenuItem("Flower Kingdom/8 - Generate BeeKing UI Icons")]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(OutDir);

            // Multi-layered 9-slice UI Frames (128x128)
            WriteFrame("Frame_ChitinPanel", 128, 22, 4, new Color(0.105f, 0.078f, 0.055f, 0.97f), new Color(0.86f, 0.64f, 0.28f, 0.92f), true);
            WriteFrame("Frame_AmberCard", 128, 18, 3, new Color(0.165f, 0.125f, 0.088f, 0.97f), new Color(0.68f, 0.49f, 0.25f, 0.88f), false);
            WriteFrame("Frame_GoldButton", 128, 18, 3, new Color(0.90f, 0.59f, 0.14f, 1f), new Color(1f, 0.88f, 0.50f, 1f), false);
            WriteFrame("Frame_MossButton", 128, 18, 3, new Color(0.24f, 0.50f, 0.28f, 1f), new Color(0.56f, 0.86f, 0.48f, 1f), false);
            WriteFrame("Frame_DangerBanner", 128, 16, 3, new Color(0.42f, 0.11f, 0.09f, 0.97f), ColCrimson, false);

            // Resource Icons (128x128)
            WriteIcon("Icon_Nectar", DrawNectar);
            WriteIcon("Icon_Pollen", DrawPollen);
            WriteIcon("Icon_Wax", DrawWax);
            WriteIcon("Icon_AdaptationMark", DrawAdaptationMark);

            // Role & Specialist Icons
            WriteIcon("Icon_Role_Queen", (p, s) => DrawBeeBadge(p, s, ColGoldBright, 1.15f, true));
            WriteIcon("Icon_Role_Worker", (p, s) => DrawBeeBadge(p, s, ColWax, 0.95f, false));
            WriteIcon("Icon_Role_Scout", (p, s) => DrawBeeBadge(p, s, ColJade, 0.90f, false));
            WriteIcon("Icon_Role_Guard", (p, s) => DrawBeeBadge(p, s, ColCrimson, 1.05f, true));
            WriteIcon("Icon_Role_Spitter", DrawSpitterNeedleBadge);
            WriteIcon("Icon_Role_YoungQueen", (p, s) => DrawBeeBadge(p, s, ColOrchid, 1.10f, true));
            WriteIcon("Icon_Room_Quarters", DrawRoomQuarters);
            WriteIcon("Icon_Room_Healing", DrawRoomHealing);
            WriteIcon("Icon_AutoForage", DrawAutoForage);
            WriteIcon("Icon_MiniBoss", (p, s) => DrawThreat(p, s, ColOrchid, 5));
            WriteIcon("Icon_QuestChest", DrawQuestChest);
            WriteIcon("Icon_TierStack", DrawTierStack);
            WriteIcon("Icon_BattleSwords", DrawBattleSwords);
            WriteIcon("Icon_RoyalJelly", DrawRoyalJelly);
            WriteIcon("Icon_Spec_Lua", (p, s) => DrawSpecialistBadge(p, s, ColJade, 0));
            WriteIcon("Icon_Spec_HoPhach", (p, s) => DrawSpecialistBadge(p, s, ColNectar, 1));
            WriteIcon("Icon_Spec_Mam", (p, s) => DrawSpecialistBadge(p, s, ColMoss, 2));

            // Commands
            WriteIcon("Icon_Cmd_Shield", (p, s) => DrawShield(p, s, ColGoldBright, ColNectar));
            WriteIcon("Icon_Cmd_Retreat", (p, s) => DrawArrow(p, s, ColWax, true));
            WriteIcon("Icon_Cmd_Hold", (p, s) => DrawShield(p, s, ColCream, ColMoss));
            WriteIcon("Icon_Cmd_Reinforce", (p, s) => DrawArrow(p, s, ColJade, false));

            // 6 Distinct Accessible Threat Badges
            WriteIcon("Icon_Hazard_Ant", (p, s) => DrawThreat(p, s, ColCrimson, 0));
            WriteIcon("Icon_Hazard_Spider", (p, s) => DrawThreat(p, s, ColCream, 1));
            WriteIcon("Icon_Hazard_Hornet", (p, s) => DrawThreat(p, s, ColNectar, 2));
            WriteIcon("Icon_Hazard_Rival", (p, s) => DrawThreat(p, s, ColOrchid, 3));
            WriteIcon("Icon_Hazard_Borer", (p, s) => DrawThreat(p, s, ColGoldBright, 4));
            WriteIcon("Icon_Hazard_Boss", (p, s) => DrawThreat(p, s, ColCrimson, 5));

            // Navigation
            WriteIcon("Icon_Nav_Hive", DrawNavHive);
            WriteIcon("Icon_Nav_Valley", DrawNavValley);
            WriteIcon("Icon_Nav_Squad", DrawNavSquad);
            WriteIcon("Icon_Nav_Mutation", DrawNavMutation);
            WriteIcon("Icon_Nav_Home", DrawNavHome);
            WriteIcon("Icon_Nav_Settings", DrawNavSettings);
            WriteIcon("Icon_HexBadge", DrawHexBadge);

            // 9 Custom Illustrated Roguelike Pollen Blessing Icons (256x256 crisp emblems)
            WriteIcon256("Icon_Blessing_0_VenomChainBurst", DrawBlessingVenomChain);
            WriteIcon256("Icon_Blessing_1_WaxShieldPollen", DrawBlessingWaxShieldPollen);
            WriteIcon256("Icon_Blessing_2_AssassinCritReset", DrawBlessingAssassinCrit);
            WriteIcon256("Icon_Blessing_3_ThornCarapace", DrawBlessingThornCarapace);
            WriteIcon256("Icon_Blessing_4_SwiftForager", DrawBlessingSwiftForager);
            WriteIcon256("Icon_Blessing_5_RoyalFrenzy", DrawBlessingRoyalFrenzy);
            WriteIcon256("Icon_Blessing_6_HiveFortress", DrawBlessingHiveFortress);
            WriteIcon256("Icon_Blessing_7_TwinVenomBolt", DrawBlessingTwinVenom);
            WriteIcon256("Icon_Blessing_8_GoldenLarvaBloom", DrawBlessingGoldenLarvaBloom);

            AssetDatabase.Refresh();
            ConfigureAllSprites();
            Debug.Log("BeeKing custom icons and frames generated.");
        }

        public static void ConfigureAllSprites()
        {
            ConfigureFolderSprites(OutDir, true);
            ConfigureFolderSprites("Assets/FlowerKingdom/Icons", false);
            ConfigureFolderSprites("Assets/FlowerKingdom/VFX", false);
        }

        static void ConfigureFolderSprites(string folder, bool apply9Slice)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!ti) continue;
                bool changed = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
                if (apply9Slice && Path.GetFileName(path).StartsWith("Frame_"))
                {
                    var border = new Vector4(28, 28, 28, 28);
                    if (ti.spriteBorder != border) { ti.spriteBorder = border; changed = true; }
                }
                if (changed) ti.SaveAndReimport();
            }
        }

        static void WriteFrame(string name, int size, int radius, int border, Color fill, Color edge, bool hexPattern = false)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float vGrad = y / (float)(size - 1);
                Color gradFill = Color.Lerp(fill * 0.86f, fill * 1.12f, vGrad);
                gradFill.a = fill.a;

                for (int x = 0; x < size; x++)
                {
                    float d = SignedDistRoundBox(new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f), new Vector2(size * 0.5f - 1.5f, size * 0.5f - 1.5f), radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f) { pixels[y * size + x] = Color.clear; continue; }

                    Color baseCol = gradFill;
                    if (hexPattern && d < -border - 2f)
                    {
                        float hx = Mathf.Abs(((x % 24) - 12f) * 0.866f);
                        float hy = Mathf.Abs((y % 22) - 11f);
                        if (Mathf.Max(hx + hy * 0.5f, hy) > 8.8f) baseCol = Color.Lerp(baseCol, edge, 0.06f);
                    }

                    float outerRim = Mathf.Clamp01((d + border) * 0.9f);
                    Color c = Color.Lerp(baseCol, edge, outerRim);
                    if (d > -border - 2.5f && d < -border - 0.5f) c = Color.Lerp(c, Color.black, 0.25f);
                    if (y > size - border - 6 && d < -border * 0.35f) c = Color.Lerp(c, Color.white, 0.14f);
                    c.a *= alpha;
                    pixels[y * size + x] = c;
                }
            }
            SavePng(Path.Combine(OutDir, name + ".png"), size, pixels);
        }

        static void WriteIcon(string name, Action<Color[], int> draw)
        {
            const int S = 128;
            var px = new Color[S * S];
            draw(px, S);
            SavePng(Path.Combine(OutDir, name + ".png"), S, px);
        }

        static void WriteIcon256(string name, Action<Color[], int> draw)
        {
            const int S = 256;
            var px = new Color[S * S];
            draw(px, S);
            SavePng(Path.Combine(OutDir, name + ".png"), S, px);
        }

        static void SavePng(string path, int size, Color[] pixels)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static float SignedDistRoundBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + Vector2.one * r;
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + Vector2.Max(q, Vector2.zero).magnitude - r;
        }

        static float DistHex(Vector2 p, float r)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float k = -0.8660254f; // -sqrt(3)/2
            float c = Mathf.Max(p.x * 0.8660254f + p.y * 0.5f, p.y);
            return c - r + (k * 0f);
        }

        static void PaintDisc(Color[] px, int s, Vector2 center, float radius, Color col)
        {
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) - radius;
                float a = Mathf.Clamp01(0.5f - d);
                if (a > 0f) Blend(ref px[y * s + x], col, a);
            }
        }

        static void PaintHexBg(Color[] px, int s, Color fill, Color rim)
        {
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = DistHex(new Vector2(x, y) - c, s * 0.42f);
                float a = Mathf.Clamp01(0.5f - d);
                if (a <= 0f) continue;
                float r = Mathf.Clamp01((d + 5f) * 0.5f);
                Blend(ref px[y * s + x], Color.Lerp(fill, rim, r), a);
            }
        }

        static void PaintSegment(Color[] px, int s, Vector2 a, Vector2 b, float thick, Color col)
        {
            Vector2 ab = b - a;
            float lenSq = Mathf.Max(0.001f, ab.sqrMagnitude);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                float d = Vector2.Distance(p, a + ab * t) - thick;
                float alpha = Mathf.Clamp01(0.5f - d);
                if (alpha > 0f) Blend(ref px[y * s + x], col, alpha);
            }
        }

        static void Blend(ref Color dst, Color src, float coverage)
        {
            float sa = src.a * coverage;
            float outA = sa + dst.a * (1f - sa);
            if (outA < 0.0001f) return;
            dst = new Color(
                (src.r * sa + dst.r * dst.a * (1f - sa)) / outA,
                (src.g * sa + dst.g * dst.a * (1f - sa)) / outA,
                (src.b * sa + dst.b * dst.a * (1f - sa)) / outA,
                outA
            );
        }

        static void DrawNectar(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColGold);
            Vector2 c = new Vector2(s * 0.5f, s * 0.44f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y) - c;
                float r = 26f * Mathf.Clamp01(1f - p.y / 62f);
                if (p.y < 0f) r = 26f;
                float d = p.y >= 0f ? Mathf.Abs(p.x) - r : p.magnitude - 26f;
                if (p.y > 42f) d = 10f;
                float a = Mathf.Clamp01(0.5f - d);
                if (a > 0f)
                {
                    Color grad = Color.Lerp(ColNectar, ColGoldBright, Mathf.Clamp01((y - 25f) / 60f));
                    Blend(ref px[y * s + x], grad, a);
                }
            }
            PaintDisc(px, s, new Vector2(s * 0.43f, s * 0.42f), 6f, new Color(1f, 0.96f, 0.8f, 0.7f));
        }

        static void DrawPollen(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColPollen);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * Mathf.PI / 3f;
                PaintDisc(px, s, c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 22f, 12f, ColPollen);
            }
            PaintDisc(px, s, c, 15f, ColNectar);
            PaintDisc(px, s, c + new Vector2(-4f, 4f), 6f, ColCream);
        }

        static void DrawWax(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColWax);
            Vector2[] offsets = { new Vector2(-18f, -12f), new Vector2(18f, -12f), new Vector2(0f, 18f) };
            foreach (var o in offsets)
            {
                Vector2 c = new Vector2(s * 0.5f, s * 0.5f) + o;
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = DistHex(new Vector2(x, y) - c, 15f);
                    float a = Mathf.Clamp01(0.5f - d);
                    if (a > 0f) Blend(ref px[y * s + x], d > -3.5f ? ColGold : ColWax, a);
                }
            }
        }

        static void DrawAdaptationMark(Color[] px, int s)
        {
            PaintHexBg(px, s, new Color(0.08f, 0.22f, 0.20f, 1f), ColJade);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintSegment(px, s, c + new Vector2(-18f, 22f), c + new Vector2(18f, -22f), 5f, ColJade);
            PaintSegment(px, s, c + new Vector2(18f, 22f), c + new Vector2(-18f, -22f), 5f, ColGoldBright);
            PaintDisc(px, s, c, 10f, ColCream);
        }

        static void DrawBeeBadge(Color[] px, int s, Color accent, float scale, bool armored)
        {
            PaintHexBg(px, s, ColCard, accent);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            // Wings
            PaintDisc(px, s, c + new Vector2(-20f, 12f) * scale, 14f * scale, new Color(0.95f, 0.96f, 0.90f, 0.78f));
            PaintDisc(px, s, c + new Vector2(20f, 12f) * scale, 14f * scale, new Color(0.95f, 0.96f, 0.90f, 0.78f));
            // Abdomen + Thorax + Head
            PaintDisc(px, s, c + new Vector2(0f, -14f) * scale, 15f * scale, accent);
            PaintDisc(px, s, c + new Vector2(0f, -14f) * scale, 7f * scale, ColDark);
            PaintDisc(px, s, c + new Vector2(0f, 4f) * scale, 12f * scale, armored ? ColGoldBright : ColDark);
            PaintDisc(px, s, c + new Vector2(0f, 20f) * scale, 9f * scale, ColDark);
        }

        static void DrawSpecialistBadge(Color[] px, int s, Color accent, int kind)
        {
            PaintHexBg(px, s, ColDark, accent);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            if (kind == 0) { PaintSegment(px, s, c + new Vector2(-24, -18), c + new Vector2(0, 18), 5f, accent); PaintSegment(px, s, c + new Vector2(0, 18), c + new Vector2(24, -4), 5f, ColCream); }
            else if (kind == 1) { DrawShield(px, s, accent, ColGoldBright); }
            else { PaintDisc(px, s, c, 20f, accent); PaintDisc(px, s, c + new Vector2(0, 14), 10f, ColCream); }
        }

        static void DrawShield(Color[] px, int s, Color rim, Color fill)
        {
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y) - c;
                float w = p.y > 0f ? 32f : Mathf.Lerp(4f, 32f, (p.y + 38f) / 38f);
                float d = Mathf.Max(Mathf.Abs(p.x) - w, Mathf.Abs(p.y) - 34f);
                float a = Mathf.Clamp01(0.5f - d);
                if (a > 0f) Blend(ref px[y * s + x], d > -5f ? rim : fill, a);
            }
        }

        static void DrawArrow(Color[] px, int s, Color col, bool left)
        {
            PaintHexBg(px, s, ColCard, col);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            float dir = left ? -1f : 1f;
            PaintSegment(px, s, c + new Vector2(-22f * dir, 0f), c + new Vector2(20f * dir, 0f), 6f, col);
            PaintSegment(px, s, c + new Vector2(22f * dir, 0f), c + new Vector2(4f * dir, 18f), 6f, col);
            PaintSegment(px, s, c + new Vector2(22f * dir, 0f), c + new Vector2(4f * dir, -18f), 6f, col);
        }

        static void DrawThreat(Color[] px, int s, Color accent, int shape)
        {
            PaintHexBg(px, s, new Color(0.28f, 0.08f, 0.07f, 1f), accent);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            if (shape == 0) // Ant jaws
            {
                PaintDisc(px, s, c, 15f, accent);
                PaintSegment(px, s, c + new Vector2(-10, 10), c + new Vector2(-22, 26), 4.5f, ColCream);
                PaintSegment(px, s, c + new Vector2(10, 10), c + new Vector2(22, 26), 4.5f, ColCream);
            }
            else if (shape == 1) // Spider web lines
            {
                for (int i = 0; i < 4; i++)
                {
                    float ang = i * Mathf.PI / 4f;
                    Vector2 v = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 28f;
                    PaintSegment(px, s, c - v, c + v, 2.5f, accent);
                }
                PaintDisc(px, s, c, 9f, ColCrimson);
            }
            else if (shape == 2 || shape == 5) // Hornet / Boss stinger & wings
            {
                PaintSegment(px, s, c + new Vector2(-28, 12), c + new Vector2(0, -6), 6f, ColCream);
                PaintSegment(px, s, c + new Vector2(28, 12), c + new Vector2(0, -6), 6f, ColCream);
                PaintDisc(px, s, c, shape == 5 ? 18f : 13f, accent);
                if (shape == 5) PaintDisc(px, s, c + new Vector2(0, 22), 8f, ColGoldBright);
            }
            else if (shape == 3) // Rival emblem
            {
                PaintDisc(px, s, c, 20f, accent);
                PaintSegment(px, s, c + new Vector2(-14, -14), c + new Vector2(14, 14), 5f, ColCream);
            }
            else // Wax Borer
            {
                PaintDisc(px, s, c + new Vector2(-10, 0), 12f, accent);
                PaintDisc(px, s, c + new Vector2(10, 0), 12f, ColWax);
            }
        }

        static void DrawNavHive(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColGoldBright);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintDisc(px, s, c, 12f, ColNectar);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                PaintDisc(px, s, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 24f, 8f, ColWax);
            }
        }

        static void DrawNavValley(Color[] px, int s)
        {
            PaintHexBg(px, s, new Color(0.12f, 0.24f, 0.14f, 1f), ColMoss);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintSegment(px, s, c + new Vector2(-24, -18), c + new Vector2(0, 18), 5f, ColGoldBright);
            PaintSegment(px, s, c + new Vector2(0, 18), c + new Vector2(24, -12), 5f, ColGoldBright);
            PaintDisc(px, s, c + new Vector2(0, 18), 9f, ColPollen);
        }

        static void DrawNavSquad(Color[] px, int s) => DrawBeeBadge(px, s, ColNectar, 1f, false);
        static void DrawNavMutation(Color[] px, int s) => DrawAdaptationMark(px, s);

        static void DrawNavHome(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColGoldBright);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintSegment(px, s, c + new Vector2(-24, 2), c + new Vector2(0, 24), 6f, ColCream);
            PaintSegment(px, s, c + new Vector2(24, 2), c + new Vector2(0, 24), 6f, ColCream);
            PaintSegment(px, s, c + new Vector2(-16, 4), c + new Vector2(-16, -22), 6f, ColGoldBright);
            PaintSegment(px, s, c + new Vector2(16, 4), c + new Vector2(16, -22), 6f, ColGoldBright);
            PaintSegment(px, s, c + new Vector2(-16, -22), c + new Vector2(16, -22), 6f, ColGoldBright);
        }

        static void DrawNavSettings(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColWax);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                PaintDisc(px, s, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 22f, 7f, ColWax);
            }
            PaintDisc(px, s, c, 15f, ColGoldBright);
            PaintDisc(px, s, c, 7f, ColCard);
        }

        static void DrawHexBadge(Color[] px, int s)
        {
            PaintHexBg(px, s, new Color(0.13f, 0.10f, 0.08f, 0.92f), ColGoldBright);
        }

        static void DrawQuestChest(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColGoldBright);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintSegment(px, s, c + new Vector2(-22, -16), c + new Vector2(22, -16), 12f, ColNectar);
            PaintSegment(px, s, c + new Vector2(-22, 6), c + new Vector2(22, 6), 8f, ColGoldBright);
            PaintDisc(px, s, c + new Vector2(0, 0), 7f, ColCream);
        }

        static void DrawTierStack(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColWax);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintSegment(px, s, c + new Vector2(-22, -20), c + new Vector2(22, -20), 5f, ColGold);
            PaintSegment(px, s, c + new Vector2(-22, 0), c + new Vector2(22, 0), 5f, ColGoldBright);
            PaintSegment(px, s, c + new Vector2(-22, 20), c + new Vector2(22, 20), 5f, ColCream);
        }

        static void DrawBattleSwords(Color[] px, int s)
        {
            PaintHexBg(px, s, new Color(0.28f, 0.08f, 0.07f, 1f), ColCrimson);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintSegment(px, s, c + new Vector2(-22, -22), c + new Vector2(22, 22), 5f, ColCream);
            PaintSegment(px, s, c + new Vector2(22, -22), c + new Vector2(-22, 22), 5f, ColGoldBright);
        }

        static void DrawRoyalJelly(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColJade);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintDisc(px, s, c, 24f, ColGoldBright);
            PaintDisc(px, s, c + new Vector2(-6, 6), 9f, ColCream);
        }

        static void DrawSpitterNeedleBadge(Color[] px, int s)
        {
            Color lime = new Color(0.28f, 0.96f, 0.46f, 1f);
            PaintHexBg(px, s, new Color(0.08f, 0.19f, 0.12f, 1f), lime);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintSegment(px, s, c + new Vector2(-24f, -20f), c + new Vector2(26f, 24f), 4.5f, lime);
            PaintSegment(px, s, c + new Vector2(6f, 6f), c + new Vector2(28f, 26f), 2.5f, ColCream);
            PaintSegment(px, s, c + new Vector2(-22f, -6f), c + new Vector2(-8f, -20f), 4f, ColGoldBright);
        }

        static void DrawRoomQuarters(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColGoldBright);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintDisc(px, s, c + new Vector2(-14, -8), 10f, ColNectar);
            PaintDisc(px, s, c + new Vector2(14, -8), 10f, ColPollen);
            PaintDisc(px, s, c + new Vector2(0, 14), 10f, ColCream);
        }

        static void DrawRoomHealing(Color[] px, int s)
        {
            PaintHexBg(px, s, new Color(0.09f, 0.22f, 0.15f, 1f), ColMoss);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintSegment(px, s, c + new Vector2(-20, 0), c + new Vector2(20, 0), 7f, new Color(0.35f, 1f, 0.58f, 1f));
            PaintSegment(px, s, c + new Vector2(0, -20), c + new Vector2(0, 20), 7f, new Color(0.35f, 1f, 0.58f, 1f));
        }

        static void DrawAutoForage(Color[] px, int s)
        {
            PaintHexBg(px, s, ColCard, ColPollen);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            PaintSegment(px, s, c + new Vector2(-22, 10), c + new Vector2(18, 10), 4.5f, ColGoldBright);
            PaintSegment(px, s, c + new Vector2(18, 10), c + new Vector2(6, 22), 4.5f, ColGoldBright);
            PaintSegment(px, s, c + new Vector2(22, -10), c + new Vector2(-18, -10), 4.5f, ColPollen);
            PaintSegment(px, s, c + new Vector2(-18, -10), c + new Vector2(-6, -22), 4.5f, ColPollen);
        }

        // ========= 9 CUSTOM ILLUSTRATED 256x256 ROGUELIKE POLLEN BLESSING EMBLEMS =========
        static void PaintBlessingMedallion(Color[] px, int s, Color bgDark, Color glowCol, Color rimCol)
        {
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            float hexR = s * 0.44f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y) - c;
                float d = DistHex(p, hexR);
                float a = Mathf.Clamp01(0.5f - d);
                if (a <= 0f) continue;

                float rNorm = Mathf.Clamp01(p.magnitude / hexR);
                Color col = Color.Lerp(Color.Lerp(bgDark, glowCol, 0.36f), bgDark * 0.72f, Mathf.Pow(rNorm, 1.35f));
                col.a = 1f;

                // Subtle honeycomb cell sheen inside medallion
                float gx = x / 26f, gy = y / 22.5f;
                float rowOff = (Mathf.FloorToInt(gy) % 2) * 0.5f;
                float fx = Mathf.Abs(Mathf.Repeat(gx + rowOff, 1f) - 0.5f);
                float fy = Mathf.Abs(Mathf.Repeat(gy, 1f) - 0.5f);
                float hd = Mathf.Max(fx, fx * 0.5f + fy * 0.866f);
                if (hd > 0.43f) col = Color.Lerp(col, glowCol, 0.10f * (1f - rNorm));

                // Soft central aura
                float halo = Mathf.Exp(-rNorm * rNorm * 3.2f);
                col = Color.Lerp(col, glowCol, halo * 0.30f);

                // Double bevelled golden/accent border
                if (d > -10f && d <= -7f) col = Color.Lerp(col, Color.black, 0.45f);
                else if (d > -7f) col = Color.Lerp(rimCol, ColCream, Mathf.Clamp01((p.y / hexR) * 0.35f + 0.15f));

                Blend(ref px[y * s + x], col, a);
            }
        }

        static void PaintRing(Color[] px, int s, Vector2 center, float radius, float thick, Color col)
        {
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Abs(Vector2.Distance(new Vector2(x, y), center) - radius) - thick * 0.5f;
                float a = Mathf.Clamp01(0.5f - d);
                if (a > 0f) Blend(ref px[y * s + x], col, a);
            }
        }

        static void PaintTeardrop(Color[] px, int s, Vector2 baseCenter, float radius, float tipHeight, Color colBot, Color colTop)
        {
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y) - baseCenter;
                float d;
                if (p.y <= 0f) d = p.magnitude - radius;
                else if (p.y <= tipHeight)
                {
                    float t = p.y / tipHeight;
                    float w = radius * Mathf.Pow(1f - t, 0.88f);
                    d = Mathf.Abs(p.x) - w;
                }
                else d = 10f;
                float a = Mathf.Clamp01(0.5f - d);
                if (a > 0f)
                {
                    Color c = Color.Lerp(colBot, colTop, Mathf.Clamp01((p.y + radius) / (radius + tipHeight)));
                    Blend(ref px[y * s + x], c, a);
                }
            }
        }

        static void PaintStar4(Color[] px, int s, Vector2 center, float armLen, float coreR, Color col)
        {
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(Mathf.Abs(x - center.x), Mathf.Abs(y - center.y));
                float d1 = (p.x / armLen) + (p.y / coreR) - 1f;
                float d2 = (p.y / armLen) + (p.x / coreR) - 1f;
                float d = Mathf.Min(d1, d2) * coreR;
                float a = Mathf.Clamp01(0.5f - d);
                if (a > 0f) Blend(ref px[y * s + x], col, a);
            }
        }

        // 0: Nọc Độc Dây Chuyền (Exploding Emerald Venom Droplet + 3 Chain Splash Globules)
        static void DrawBlessingVenomChain(Color[] px, int s)
        {
            Color emBright = new Color(0.32f, 0.98f, 0.50f, 1f);
            Color emDeep = new Color(0.08f, 0.56f, 0.28f, 1f);
            PaintBlessingMedallion(px, s, new Color(0.05f, 0.15f, 0.10f, 1f), emBright, new Color(0.34f, 0.88f, 0.46f, 1f));
            Vector2 c = new Vector2(s * 0.5f, s * 0.48f);

            // Glowing shock-wave ring & chain arcs connecting 3 outer venom globules
            PaintRing(px, s, c, 58f, 4.5f, new Color(0.45f, 1f, 0.58f, 0.65f));
            Vector2[] sats = { c + new Vector2(-56, 36), c + new Vector2(56, 34), c + new Vector2(4, -56) };
            foreach (var st in sats)
            {
                PaintSegment(px, s, c, st, 4.5f, new Color(0.40f, 1f, 0.56f, 0.85f));
                PaintDisc(px, s, st, 15f, emDeep);
                PaintDisc(px, s, st + new Vector2(-2, 2), 11f, emBright);
                PaintDisc(px, s, st + new Vector2(-4, 4), 4f, ColCream);
            }
            // Central toxic venom drop
            PaintTeardrop(px, s, c + new Vector2(0, -10), 28f, 46f, emDeep, emBright);
            PaintDisc(px, s, c + new Vector2(-9, -6), 7.5f, new Color(0.88f, 1f, 0.90f, 0.85f));
        }

        // 1: Phấn Hoa Giáp Sáp (Golden Wax Heater Shield + Blooming Pollen Blossom)
        static void DrawBlessingWaxShieldPollen(Color[] px, int s)
        {
            PaintBlessingMedallion(px, s, new Color(0.16f, 0.11f, 0.04f, 1f), ColPollen, ColGoldBright);
            Vector2 c = new Vector2(s * 0.5f, s * 0.50f);

            // Protective golden halo ring
            PaintRing(px, s, c, 66f, 4f, new Color(1f, 0.90f, 0.48f, 0.52f));

            // Faceted Wax Shield silhouette
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y) - c;
                float halfW = p.y >= -6f ? 44f : Mathf.Lerp(44f, 4f, Mathf.Clamp01((-p.y - 6f) / 56f));
                bool inside = Mathf.Abs(p.x) <= halfW && p.y <= 46f && p.y >= -60f;
                if (!inside) continue;
                bool edge = Mathf.Abs(p.x) > halfW - 6f || p.y > 40f;
                Color fill = p.x < 0f ? ColGoldBright : ColNectar;
                if (edge) fill = ColCream;
                Blend(ref px[y * s + x], fill, 1f);
            }
            // Glowing Pollen Blossom centered on shield
            Vector2 fc = c + new Vector2(0, 2);
            for (int k = 0; k < 5; k++)
            {
                float a = k * Mathf.PI * 2f / 5f + Mathf.PI * 0.5f;
                PaintDisc(px, s, fc + new Vector2(Mathf.Cos(a) * 16f, Mathf.Sin(a) * 16f), 11f, ColCream);
            }
            PaintDisc(px, s, fc, 10f, ColNectar);
            PaintDisc(px, s, fc + new Vector2(-3, 3), 4f, ColCream);
        }

        // 2: Sát Thủ Liên Hoàn (Crossed Cyan Wind Blades + Crit Star + Reset Arc)
        static void DrawBlessingAssassinCrit(Color[] px, int s)
        {
            Color cyan = new Color(0.32f, 0.94f, 1f, 1f);
            Color teal = new Color(0.10f, 0.52f, 0.68f, 1f);
            PaintBlessingMedallion(px, s, new Color(0.05f, 0.14f, 0.18f, 1f), cyan, cyan);
            Vector2 c = new Vector2(s * 0.5f, s * 0.50f);

            // Speed-reset circular arc
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y) - c;
                float ang = Mathf.Atan2(p.y, p.x);
                if (ang > -2.2f && ang < 2.1f)
                {
                    float d = Mathf.Abs(p.magnitude - 62f) - 3.5f;
                    float a = Mathf.Clamp01(0.5f - d);
                    if (a > 0f) Blend(ref px[y * s + x], new Color(0.45f, 0.96f, 1f, 0.72f), a);
                }
            }
            // Crossed razor wind-daggers
            PaintSegment(px, s, c + new Vector2(-46, -42), c + new Vector2(48, 44), 9f, teal);
            PaintSegment(px, s, c + new Vector2(-44, -40), c + new Vector2(46, 42), 5f, cyan);
            PaintSegment(px, s, c + new Vector2(-46, 42), c + new Vector2(48, -44), 9f, teal);
            PaintSegment(px, s, c + new Vector2(-44, 40), c + new Vector2(46, -42), 5f, cyan);

            // Bright 4-point Critical Strike starburst at center
            PaintStar4(px, s, c, 46f, 11f, ColCream);
            PaintDisc(px, s, c, 10f, cyan);
        }

        // 3: Giáp Gai Phản Đòn (Heavy Spiked Amber Carapace)
        static void DrawBlessingThornCarapace(Color[] px, int s)
        {
            Color fiery = new Color(0.98f, 0.54f, 0.22f, 1f);
            Color bronze = new Color(0.58f, 0.28f, 0.10f, 1f);
            PaintBlessingMedallion(px, s, new Color(0.18f, 0.09f, 0.04f, 1f), fiery, fiery);
            Vector2 c = new Vector2(s * 0.5f, s * 0.48f);

            // 6 outward golden-orange thorns
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI * 2f / 6f + Mathf.PI / 6f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                PaintSegment(px, s, c + dir * 28f, c + dir * 68f, 7.5f, fiery);
                PaintSegment(px, s, c + dir * 34f, c + dir * 70f, 3.5f, ColCream);
            }
            // Heavy armored hexagonal core carapace
            PaintDisc(px, s, c, 38f, bronze);
            PaintDisc(px, s, c, 30f, fiery);
            PaintRing(px, s, c, 34f, 4f, ColGoldBright);
            PaintSegment(px, s, c + new Vector2(-24, 6), c + new Vector2(24, 6), 4.5f, bronze);
            PaintSegment(px, s, c + new Vector2(-20, -10), c + new Vector2(20, -10), 4.5f, bronze);
            PaintDisc(px, s, c + new Vector2(-10, 14), 6f, new Color(1f, 0.94f, 0.78f, 0.75f));
        }

        // 4: Thợ Mật Thần Tốc (Golden Speed Wings + Honey Drop + Wind Streaks)
        static void DrawBlessingSwiftForager(Color[] px, int s)
        {
            Color leaf = new Color(0.42f, 0.90f, 0.48f, 1f);
            PaintBlessingMedallion(px, s, new Color(0.06f, 0.16f, 0.09f, 1f), leaf, leaf);
            Vector2 c = new Vector2(s * 0.5f, s * 0.50f);

            // Emerald-gold speed trails streaming left
            PaintSegment(px, s, c + new Vector2(-64, 24), c + new Vector2(-8, 24), 5f, leaf);
            PaintSegment(px, s, c + new Vector2(-72, 2), c + new Vector2(-14, 2), 6f, ColPollen);
            PaintSegment(px, s, c + new Vector2(-58, -20), c + new Vector2(-6, -20), 5f, leaf);

            // Swept aerodynamic twin wings
            PaintSegment(px, s, c + new Vector2(-12, 0), c + new Vector2(44, 42), 14f, ColCream);
            PaintSegment(px, s, c + new Vector2(-8, -6), c + new Vector2(54, 16), 12f, ColPollen);

            // Golden Nectar Drop carried swiftly
            PaintTeardrop(px, s, c + new Vector2(18, -28), 22f, 34f, ColNectar, ColGoldBright);
            PaintDisc(px, s, c + new Vector2(12, -26), 5.5f, ColCream);
        }

        // 5: Phấn Hoa Cuồng Nhiệt (Blazing Crimson-Gold Royal Fury Flame + Heart/Vitality Core)
        static void DrawBlessingRoyalFrenzy(Color[] px, int s)
        {
            Color fury = new Color(0.98f, 0.34f, 0.28f, 1f);
            PaintBlessingMedallion(px, s, new Color(0.20f, 0.05f, 0.05f, 1f), fury, fury);
            Vector2 c = new Vector2(s * 0.5f, s * 0.44f);

            // Outer crimson flame tear + inner golden flame
            PaintTeardrop(px, s, c + new Vector2(-22, -6), 24f, 48f, fury, ColNectar);
            PaintTeardrop(px, s, c + new Vector2(22, -6), 24f, 48f, fury, ColNectar);
            PaintTeardrop(px, s, c, 36f, 70f, fury, ColGoldBright);
            PaintTeardrop(px, s, c + new Vector2(0, -6), 22f, 44f, ColNectar, ColCream);

            // Healing/Vitality bright plus inside flame heart
            PaintSegment(px, s, c + new Vector2(-14, -4), c + new Vector2(14, -4), 5.5f, fury);
            PaintSegment(px, s, c + new Vector2(0, -18), c + new Vector2(0, 10), 5.5f, fury);
        }

        // 6: Lõi Tổ Kim Cương (Faceted Golden Diamond Honeycomb + Royal Crown)
        static void DrawBlessingHiveFortress(Color[] px, int s)
        {
            PaintBlessingMedallion(px, s, new Color(0.16f, 0.11f, 0.04f, 1f), ColGoldBright, ColGoldBright);
            Vector2 c = new Vector2(s * 0.5f, s * 0.46f);

            // Faceted glowing diamond-hex core
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y) - c;
                float d = (Mathf.Abs(p.x) / 48f) + (Mathf.Abs(p.y) / 54f) - 1f;
                float a = Mathf.Clamp01(0.5f - d * 48f);
                if (a <= 0f) continue;
                Color col = (p.y > 0f && p.x < 0f) ? ColCream : (p.y > 0f ? ColPollen : (p.x < 0f ? ColGoldBright : ColNectar));
                Blend(ref px[y * s + x], col, a);
            }
            // Inner diamond gleam
            PaintStar4(px, s, c, 28f, 7f, ColCream);

            // Miniature 3-peak Royal Crown atop the fortress core
            Vector2 cr = c + new Vector2(0, 50f);
            PaintSegment(px, s, cr + new Vector2(-28, -4), cr + new Vector2(28, -4), 6f, ColGoldBright);
            PaintSegment(px, s, cr + new Vector2(-26, -4), cr + new Vector2(-32, 18), 5f, ColGoldBright);
            PaintSegment(px, s, cr + new Vector2(-32, 18), cr + new Vector2(-12, 4), 4.5f, ColGoldBright);
            PaintSegment(px, s, cr + new Vector2(-12, 4), cr + new Vector2(0, 24), 5.5f, ColCream);
            PaintSegment(px, s, cr + new Vector2(0, 24), cr + new Vector2(12, 4), 5.5f, ColCream);
            PaintSegment(px, s, cr + new Vector2(12, 4), cr + new Vector2(32, 18), 4.5f, ColGoldBright);
            PaintSegment(px, s, cr + new Vector2(32, 18), cr + new Vector2(26, -4), 5f, ColGoldBright);
        }

        // 7: Độc Châm Song Tiễn (Parallel Twin Emerald-Teal Venom Bolts)
        static void DrawBlessingTwinVenom(Color[] px, int s)
        {
            Color jade = new Color(0.24f, 0.94f, 0.72f, 1f);
            Color deep = new Color(0.06f, 0.48f, 0.38f, 1f);
            PaintBlessingMedallion(px, s, new Color(0.04f, 0.15f, 0.14f, 1f), jade, jade);
            Vector2 c = new Vector2(s * 0.5f, s * 0.50f);

            // Two sleek parallel diagonal venom bolts streaking upper-right
            Vector2[] offs = { new Vector2(-18, 18), new Vector2(18, -18) };
            foreach (var off in offs)
            {
                Vector2 tail = c + off + new Vector2(-42, -40);
                Vector2 head = c + off + new Vector2(42, 40);
                PaintSegment(px, s, tail, head, 9.5f, deep);
                PaintSegment(px, s, tail + new Vector2(6, 6), head, 5.5f, jade);
                PaintSegment(px, s, head + new Vector2(-18, -2), head, 5f, ColCream);
                PaintSegment(px, s, head + new Vector2(-2, -18), head, 5f, ColCream);
                PaintDisc(px, s, head, 7f, ColCream);
            }
        }

        // 8: Mùa Hoa Sinh Nở (5-Petal Rose-Gold Flower Cradling Two Royal Larva Pearls)
        static void DrawBlessingGoldenLarvaBloom(Color[] px, int s)
        {
            Color rose = new Color(1.0f, 0.68f, 0.80f, 1f);
            Color roseDeep = new Color(0.86f, 0.34f, 0.54f, 1f);
            PaintBlessingMedallion(px, s, new Color(0.18f, 0.07f, 0.12f, 1f), rose, rose);
            Vector2 c = new Vector2(s * 0.5f, s * 0.50f);

            // 5 lush petals
            for (int k = 0; k < 5; k++)
            {
                float a = k * Mathf.PI * 2f / 5f + Mathf.PI * 0.5f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                PaintDisc(px, s, c + dir * 34f, 26f, roseDeep);
                PaintDisc(px, s, c + dir * 30f, 20f, rose);
            }
            // Golden warm pollen center
            PaintDisc(px, s, c, 28f, ColNectar);
            PaintDisc(px, s, c, 22f, ColPollen);
            // Two luminous pearlescent royal larva pearls nested inside the blossom!
            PaintDisc(px, s, c + new Vector2(-10, -2), 11f, ColCream);
            PaintDisc(px, s, c + new Vector2(10, 4), 11f, ColCream);
            PaintDisc(px, s, c + new Vector2(-12, 1), 4f, Color.white);
            PaintDisc(px, s, c + new Vector2(8, 7), 4f, Color.white);
        }
    }
}
