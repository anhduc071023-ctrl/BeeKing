using System;
using UnityEngine;
using BeeKing.Data;
using BeeKing.Simulation;

namespace BeeKing.Presentation
{
    public sealed class BeeKingAssetRegistry : MonoBehaviour
    {
        [Header("Hive Section Geometry")]
        public GameObject trunkSectionPrefab;
        public GameObject combCellPrefab;
        public GameObject[] broodStagePrefabs = new GameObject[4];

        [Header("Rooms (index = (int)RoomType - 1)")]
        public GameObject[] roomActivePrefabs = new GameObject[10];
        public GameObject[] roomBuildingPrefabs = new GameObject[10];

        [Header("Bees (0=Worker, 1=Scout, 2=Guard, 3=Queen, 4=Venom, 5=Tank, 6=Assassin, 7=Mage)")]
        public GameObject[] beePrefabs = new GameObject[8];

        [Header("Mutations (index = (int)MutationId - 1)")]
        public GameObject[] mutationPrefabs = new GameObject[9];

        [Header("Enemies (0=Ant, 1=Spider, 2=HornetHunter, 3=Beetle, 4=HornetBoss)")]
        public GameObject[] enemyPrefabs = new GameObject[5];
        public GameObject antQueenPrefab;
        public GameObject spiderQueenPrefab;
        public GameObject stagBeetleBossPrefab;
        public GameObject enemyStrongholdCorePrefab;
        public GameObject playerHiveCorePrefab;

        [Header("Flowers (Bud/Bloom/Wilt)")]
        public GameObject[] wildflowerStages = new GameObject[3];
        public GameObject[] pumpkinStages = new GameObject[3];
        public GameObject[] longanStages = new GameObject[3];
        public GameObject[] pomeloStages = new GameObject[3];
        public GameObject[] lycheeStages = new GameObject[3];

        [Header("Environment Props & Mini-Bosses")]
        public GameObject motherTreePrefab;
        public GameObject honeycombClusterPrefab;
        public GameObject gardenTreePrefab;
        public GameObject gardenTrellisPrefab;
        public GameObject gardenDitchPrefab;
        public GameObject creekPoolPrefab;
        public GameObject silkGatePrefab;
        public GameObject rivalForagerPrefab;
        public GameObject rivalSentinelPrefab;
        public GameObject broadCanopyPrefab;
        public GameObject birdNestFernPrefab;
        public GameObject mossBoulderPrefab;
        public GameObject wildGingerPrefab;
        public GameObject leafLitterPrefab;
        public GameObject waxBorerPrefab;
        public GameObject mantisSoldierPrefab;
        public GameObject orchidMantisPrefab;
        public GameObject dragonflyPrefab;
        public GameObject rottenLogPrefab;
        public GameObject buttressFigPrefab;
        public GameObject mountainPeakPrefab;
        public GameObject cliffRidgePrefab;
        public GameObject lushGrassPrefab;
        public GameObject riverReedsPrefab;
        public GameObject waterLilyPrefab;
        public Material soilMaterial;

        [Header("VFX Textures")]
        public Texture2D dangerRingTex;
        public Texture2D shieldRingTex;
        public Texture2D silkWebTex;
        public Texture2D routeDotTex;
        public Texture2D pollenGlowTex;
        public Texture2D wingPulseTex;

        // Verified via prefab rig bounds: original FBX Bee_* prefabs face -X with +Y up -> Euler(0, 90, 0) aligns nose to +Z!
        public static readonly Quaternion BeeForwardCorrection = Quaternion.Euler(0f, 90f, 0f);

        public static bool IsBespokeForwardBee(BeeRole role) =>
            role == BeeRole.VenomSpitter || role == BeeRole.ArmorTank || role == BeeRole.WindAssassin || role == BeeRole.PollenMage;

        public GameObject GetBeePrefab(BeeRole role) => role switch
        {
            BeeRole.Worker => beePrefabs != null && beePrefabs.Length > 0 ? beePrefabs[0] : null,
            BeeRole.Scout => beePrefabs != null && beePrefabs.Length > 1 ? beePrefabs[1] : null,
            BeeRole.Guard => beePrefabs != null && beePrefabs.Length > 2 ? beePrefabs[2] : null,
            BeeRole.YoungQueen => beePrefabs != null && beePrefabs.Length > 3 ? beePrefabs[3] : null,
            BeeRole.VenomSpitter => beePrefabs != null && beePrefabs.Length > 4 && beePrefabs[4] ? beePrefabs[4] : beePrefabs[1],
            BeeRole.ArmorTank => beePrefabs != null && beePrefabs.Length > 5 && beePrefabs[5] ? beePrefabs[5] : beePrefabs[2],
            BeeRole.WindAssassin => beePrefabs != null && beePrefabs.Length > 6 && beePrefabs[6] ? beePrefabs[6] : beePrefabs[1],
            BeeRole.PollenMage => beePrefabs != null && beePrefabs.Length > 7 && beePrefabs[7] ? beePrefabs[7] : beePrefabs[0],
            _ => beePrefabs != null && beePrefabs.Length > 0 ? beePrefabs[0] : null
        };

        public GameObject GetThreatPrefab(ThreatType t) => t switch
        {
            ThreatType.AntRaider => enemyPrefabs[0],
            ThreatType.HiveLarvaRaider => enemyPrefabs[0],
            ThreatType.AntQueenBoss => antQueenPrefab ? antQueenPrefab : enemyPrefabs[0],
            ThreatType.SpiderAmbusher => enemyPrefabs[1],
            ThreatType.SpiderQueenBoss => spiderQueenPrefab ? spiderQueenPrefab : enemyPrefabs[1],
            ThreatType.HornetHunter => enemyPrefabs[2],
            ThreatType.RivalColony => rivalSentinelPrefab ? rivalSentinelPrefab : enemyPrefabs[2],
            ThreatType.WaxBorer => waxBorerPrefab ? waxBorerPrefab : enemyPrefabs[3],
            ThreatType.HornetBoss => enemyPrefabs[4],
            ThreatType.OrchidMantisMiniBoss => orchidMantisPrefab ? orchidMantisPrefab : enemyPrefabs[1],
            ThreatType.BeetleSoldier => enemyPrefabs[3],
            ThreatType.StagBeetleMiniBoss => stagBeetleBossPrefab ? stagBeetleBossPrefab : enemyPrefabs[3],
            ThreatType.DragonflyMiniBoss => dragonflyPrefab ? dragonflyPrefab : enemyPrefabs[2],
            ThreatType.MantisSoldier => mantisSoldierPrefab ? mantisSoldierPrefab : (orchidMantisPrefab ? orchidMantisPrefab : enemyPrefabs[1]),
            ThreatType.EnemyStrongholdGarrison => enemyStrongholdCorePrefab ? enemyStrongholdCorePrefab : (rottenLogPrefab ? rottenLogPrefab : motherTreePrefab),
            _ => enemyPrefabs[2]
        };

        // =========================================================================
        // High-Resolution Procedural VFX Textures & Multi-Layer 3D VFX Builders
        // =========================================================================
        static Mesh cachedNeedleMesh;
        static Mesh cachedSparkDiamondMesh;
        static Mesh cachedLightningBoltMesh;
        static Texture2D texSoftGlow;
        static Texture2D texHexShield;
        static Texture2D texShockwave;
        static Texture2D texTelegraphRing;
        static Texture2D texSlashArc;
        static Texture2D texVortexSwirl;
        static Texture2D texStarburst;
        static Texture2D texPollenDust;
        static Texture2D texSeismicCrater;
        static Texture2D texSpiderWeb;
        static Texture2D texAcidSplat;
        static Texture2D texElectricArc;
        static Texture2D texSonicChevron;
        static Texture2D texPheromoneArc;
        static Texture2D texLushMeadow;
        static Texture2D texRiverRipple;

        public static Mesh GetVenomNeedleMesh()
        {
            if (cachedNeedleMesh) return cachedNeedleMesh;
            var m = new Mesh { name = "VenomNeedleMesh" };
            Vector3 tip = new Vector3(0f, 0f, 0.32f);
            Vector3 tail = new Vector3(0f, 0f, -0.24f);
            Vector3 top = new Vector3(0f, 0.026f, -0.02f);
            Vector3 bot = new Vector3(0f, -0.026f, -0.02f);
            Vector3 left = new Vector3(-0.026f, 0f, -0.02f);
            Vector3 right = new Vector3(0.026f, 0f, -0.02f);
            m.vertices = new[] { tip, tail, top, bot, left, right };
            m.triangles = new[]
            {
                0, 2, 5,  0, 5, 3,  0, 3, 4,  0, 4, 2,
                1, 5, 2,  1, 3, 5,  1, 4, 3,  1, 2, 4
            };
            m.RecalculateNormals();
            m.RecalculateBounds();
            cachedNeedleMesh = m;
            return m;
        }

        public static Mesh GetSparkDiamondMesh()
        {
            if (cachedSparkDiamondMesh) return cachedSparkDiamondMesh;
            var m = new Mesh { name = "SparkDiamondMesh" };
            m.vertices = new[]
            {
                new Vector3(0f, 0.14f, 0f), new Vector3(0f, -0.14f, 0f),
                new Vector3(-0.07f, 0f, 0f), new Vector3(0.07f, 0f, 0f),
                new Vector3(0f, 0f, -0.07f), new Vector3(0f, 0f, 0.07f)
            };
            m.triangles = new[]
            {
                0, 5, 3,  0, 3, 4,  0, 4, 2,  0, 2, 5,
                1, 3, 5,  1, 4, 3,  1, 2, 4,  1, 5, 2
            };
            m.RecalculateNormals();
            m.RecalculateBounds();
            cachedSparkDiamondMesh = m;
            return m;
        }

        // Sharp jagged vertical 3D lightning bolt ribbon for Final Boss "Lôi Đình Đế Vương" (replaces generic cylinders!)
        public static Mesh GetLightningBoltMesh()
        {
            if (cachedLightningBoltMesh) return cachedLightningBoltMesh;
            var m = new Mesh { name = "LightningBoltMesh" };
            Vector3[] pts =
            {
                new Vector3( 0.00f, 1.00f,  0.00f),
                new Vector3(-0.07f, 0.80f,  0.03f),
                new Vector3( 0.08f, 0.60f, -0.04f),
                new Vector3(-0.06f, 0.40f,  0.05f),
                new Vector3( 0.05f, 0.20f, -0.02f),
                new Vector3( 0.00f, 0.00f,  0.00f)
            };
            int segs = pts.Length - 1;
            var verts = new Vector3[pts.Length * 4];
            var tris = new int[segs * 12];
            for (int i = 0; i < pts.Length; i++)
            {
                float halfW = Mathf.Lerp(0.055f, 0.018f, i / (float)segs);
                verts[i * 4 + 0] = pts[i] + new Vector3(-halfW, 0f, 0f);
                verts[i * 4 + 1] = pts[i] + new Vector3( halfW, 0f, 0f);
                verts[i * 4 + 2] = pts[i] + new Vector3(0f, 0f, -halfW);
                verts[i * 4 + 3] = pts[i] + new Vector3(0f, 0f,  halfW);
            }
            int t = 0;
            for (int i = 0; i < segs; i++)
            {
                int a = i * 4, b = (i + 1) * 4;
                tris[t++] = a + 0; tris[t++] = b + 0; tris[t++] = b + 1;
                tris[t++] = a + 0; tris[t++] = b + 1; tris[t++] = a + 1;
                tris[t++] = a + 2; tris[t++] = b + 2; tris[t++] = b + 3;
                tris[t++] = a + 2; tris[t++] = b + 3; tris[t++] = a + 3;
            }
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            cachedLightningBoltMesh = m;
            return m;
        }

        public static Texture2D GetSoftGlowVfxTex()
        {
            if (texSoftGlow) return texSoftGlow;
            const int S = 128;
            texSoftGlow = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (0.85f + 0.15f * Mathf.Cos(r * 10f));
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texSoftGlow.SetPixels32(px);
            texSoftGlow.Apply(false, false);
            return texSoftGlow;
        }

        public static Texture2D GetHexShieldVfxTex()
        {
            if (texHexShield) return texHexShield;
            const int S = 128;
            texHexShield = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float ang = Mathf.Atan2(dy, dx);
                    float hexR = r / Mathf.Max(0.75f, Mathf.Cos(Mathf.Repeat(ang + Mathf.PI / 6f, Mathf.PI / 3f) - Mathf.PI / 6f));
                    float outerRim = Mathf.Exp(-Mathf.Pow((hexR - 0.86f) / 0.065f, 2f));
                    float innerRim = Mathf.Exp(-Mathf.Pow((hexR - 0.56f) / 0.045f, 2f)) * 0.65f;
                    float grid = Mathf.Abs(Mathf.Sin(dx * 16f) * Mathf.Sin(dy * 16f)) > 0.78f ? 0.26f * (1f - r) : 0f;
                    float soft = Mathf.Clamp01(1f - r) * 0.25f;
                    float a = Mathf.Clamp01(outerRim + innerRim + grid + soft) * Mathf.Clamp01((1f - r) * 5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texHexShield.SetPixels32(px);
            texHexShield.Apply(false, false);
            return texHexShield;
        }

        // Single crisp leading-edge pressure shockwave (clean & punchy — NO jittery double-ring clutter!)
        public static Texture2D GetShockwaveVfxTex()
        {
            if (texShockwave) return texShockwave;
            const int S = 128;
            texShockwave = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float sharpOuter = Mathf.Exp(-Mathf.Pow((r - 0.89f) / 0.036f, 2f));
                    float trailIn = (r < 0.89f && r > 0.64f) ? Mathf.Pow((r - 0.64f) / 0.25f, 2.2f) * 0.42f : 0f;
                    float a = Mathf.Clamp01(sharpOuter + trailIn) * Mathf.Clamp01((1f - r) * 9f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texShockwave.SetPixels32(px);
            texShockwave.Apply(false, false);
            return texShockwave;
        }

        // Ultra-clean tactical thin ring + subtle danger disc for ground telegraphs & subtle boss footing
        public static Texture2D GetTelegraphRingVfxTex()
        {
            if (texTelegraphRing) return texTelegraphRing;
            const int S = 128;
            texTelegraphRing = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float rim = Mathf.Exp(-Mathf.Pow((r - 0.92f) / 0.026f, 2f));
                    float fill = (r < 0.90f) ? 0.12f : 0f;
                    float a = Mathf.Clamp01(rim + fill) * Mathf.Clamp01((1f - r) * 10f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texTelegraphRing.SetPixels32(px);
            texTelegraphRing.Apply(false, false);
            return texTelegraphRing;
        }

        // Tapered razor-sharp asymmetric crescent scythe arc for Orchid Mantis Boss (NOT a flower ring!)
        public static Texture2D GetSlashArcVfxTex()
        {
            if (texSlashArc) return texSlashArc;
            const int S = 128;
            texSlashArc = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float ang = Mathf.Atan2(dy, dx);
                    float arcNorm = Mathf.Clamp01(1f - Mathf.Abs(ang) / 1.95f);
                    float taper = Mathf.Pow(arcNorm, 1.35f);
                    float bladeThick = Mathf.Lerp(0.014f, 0.085f, taper);
                    float razorEdge = Mathf.Exp(-Mathf.Pow((r - 0.84f) / Mathf.Max(0.012f, bladeThick * 0.45f), 2f)) * taper;
                    float bladeBody = (r <= 0.85f && r >= 0.85f - bladeThick * 2.4f)
                        ? Mathf.Clamp01(1f - (0.85f - r) / (bladeThick * 2.4f)) * taper * 0.72f : 0f;
                    float a = Mathf.Clamp01(razorEdge * 1.15f + bladeBody) * Mathf.Clamp01((1f - r) * 8f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texSlashArc.SetPixels32(px);
            texSlashArc.Apply(false, false);
            return texSlashArc;
        }

        // Sleek twin curved wind-shear streaks for Dragonfly Boss (clean negative space, sharp motion!)
        public static Texture2D GetVortexVfxTex()
        {
            if (texVortexSwirl) return texVortexSwirl;
            const int S = 128;
            texVortexSwirl = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f || r < 0.25f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float ang = Mathf.Atan2(dy, dx);
                    float s1 = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang * 2f - r * 5.2f)), 9f);
                    float band = Mathf.Exp(-Mathf.Pow((r - 0.76f) / 0.16f, 2f));
                    float a = Mathf.Clamp01(s1 * band * 1.25f) * Mathf.Clamp01((1f - r) * 7f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texVortexSwirl.SetPixels32(px);
            texVortexSwirl.Apply(false, false);
            return texVortexSwirl;
        }

        // Heavy radial seismic ground fissures + dark impact crater for Stag Beetle & Hornet Boss slams!
        public static Texture2D GetSeismicCraterVfxTex()
        {
            if (texSeismicCrater) return texSeismicCrater;
            const int S = 128;
            texSeismicCrater = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float ang = Mathf.Atan2(dy, dx);
                    float wobble = 0.22f * Mathf.Sin(r * 13f + Mathf.Floor((ang + Mathf.PI) * 1.1f) * 2.7f);
                    float crackWave = Mathf.Abs(Mathf.Sin((ang + wobble) * 3.5f));
                    float crackWidth = Mathf.Lerp(0.08f, 0.02f, r);
                    float crack = Mathf.Clamp01(1f - crackWave / crackWidth) * Mathf.Clamp01((0.92f - r) * 3.2f);
                    float craterPit = Mathf.Exp(-r * r * 11f) * 0.78f;
                    float fractureRim = Mathf.Exp(-Mathf.Pow((r - 0.34f) / 0.07f, 2f)) * 0.52f;
                    float a = Mathf.Clamp01(crack * 0.95f + craterPit + fractureRim) * Mathf.Clamp01((1f - r) * 6f);
                    float lum = Mathf.Clamp01(0.28f + crack * 0.72f + fractureRim * 0.45f);
                    byte v = (byte)Mathf.RoundToInt(lum * 255f);
                    px[y * S + x] = new Color32(v, v, v, (byte)Mathf.RoundToInt(a * 255f));
                }
            texSeismicCrater.SetPixels32(px);
            texSeismicCrater.Apply(false, false);
            return texSeismicCrater;
        }

        // Crisp 8-spoke geometric toxic spiderweb for Spider Queen Boss!
        public static Texture2D GetSpiderWebVfxTex()
        {
            if (texSpiderWeb) return texSpiderWeb;
            const int S = 128;
            texSpiderWeb = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float ang = Mathf.Atan2(dy, dx);
                    float spokeDist = Mathf.Abs(Mathf.Sin(ang * 4f)) * Mathf.Max(0.18f, r);
                    float spokes = Mathf.Clamp01(1f - spokeDist / 0.028f) * Mathf.Clamp01((0.96f - r) * 5f);
                    float sag = 0.045f * Mathf.Abs(Mathf.Sin(ang * 4f));
                    float rings = 0f;
                    float[] rPos = { 0.24f, 0.46f, 0.68f, 0.88f };
                    for (int ri = 0; ri < rPos.Length; ri++)
                        rings = Mathf.Max(rings, Mathf.Exp(-Mathf.Pow((r - (rPos[ri] - sag)) / 0.018f, 2f)));
                    float centerHub = Mathf.Exp(-r * r * 28f) * 0.45f;
                    float a = Mathf.Clamp01(Mathf.Max(spokes * 0.90f, rings * 0.85f) + centerHub) * Mathf.Clamp01((1f - r) * 7f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texSpiderWeb.SetPixels32(px);
            texSpiderWeb.Apply(false, false);
            return texSpiderWeb;
        }

        // Organic caustic acid/venom puddle splash for Ant Queen & Stronghold Mortar!
        public static Texture2D GetAcidSplatVfxTex()
        {
            if (texAcidSplat) return texAcidSplat;
            const int S = 128;
            texAcidSplat = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float ang = Mathf.Atan2(dy, dx);
                    float u = x / (float)S, v = y / (float)S;
                    float organicEdge = 0.72f + 0.14f * Mathf.Sin(ang * 5f + 0.8f) + 0.09f * Mathf.Cos(ang * 9f - 0.5f)
                        + (Mathf.PerlinNoise(u * 6f + 2f, v * 6f + 4f) - 0.5f) * 0.18f;
                    float puddle = Mathf.SmoothStep(organicEdge + 0.06f, organicEdge - 0.05f, r);
                    float causticRim = Mathf.Exp(-Mathf.Pow((r - (organicEdge - 0.04f)) / 0.055f, 2f)) * 0.85f;
                    float droplets = (r > organicEdge && r < 0.95f)
                        ? Mathf.SmoothStep(0.76f, 0.88f, Mathf.PerlinNoise(u * 18f + 5f, v * 18f + 3f)) * 0.80f : 0f;
                    float a = Mathf.Clamp01(puddle * 0.62f + causticRim + droplets) * Mathf.Clamp01((1f - r) * 7f);
                    float lum = Mathf.Clamp01(0.55f + causticRim * 0.45f);
                    byte b = (byte)Mathf.RoundToInt(lum * 255f);
                    px[y * S + x] = new Color32(b, b, b, (byte)Mathf.RoundToInt(a * 255f));
                }
            texAcidSplat.SetPixels32(px);
            texAcidSplat.Apply(false, false);
            return texAcidSplat;
        }

        // Sharp minimal 4-point impact flash for CritSpark (clean & snappy, NO busy 8-ray flower!)
        public static Texture2D GetStarburstVfxTex()
        {
            if (texStarburst) return texStarburst;
            const int S = 128;
            texStarburst = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float crossX = Mathf.Exp(-Mathf.Abs(dy) * 18f) * Mathf.Clamp01(1f - Mathf.Abs(dx));
                    float crossY = Mathf.Exp(-Mathf.Abs(dx) * 18f) * Mathf.Clamp01(1f - Mathf.Abs(dy));
                    float core = Mathf.Exp(-r * r * 20f);
                    float a = Mathf.Clamp01(crossX + crossY + core) * Mathf.Clamp01((1f - r) * 5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texStarburst.SetPixels32(px);
            texStarburst.Apply(false, false);
            return texStarburst;
        }

        // Jagged forked electric ground arcs for Final Boss HornetBoss "Lôi Đình Đế Vương" (NOT a circle!)
        public static Texture2D GetElectricArcVfxTex()
        {
            if (texElectricArc) return texElectricArc;
            const int S = 128;
            texElectricArc = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float ang = Mathf.Atan2(dy, dx);
                    float zig = 0.28f * Mathf.Sin(r * 26f + Mathf.Floor((ang + Mathf.PI) * 1.4f) * 3.1f)
                              + 0.14f * Mathf.Cos(r * 52f);
                    float boltRay = Mathf.Abs(Mathf.Sin((ang + zig) * 3.0f)); // 6 jagged forked branches
                    float w = Mathf.Lerp(0.065f, 0.018f, r);
                    float branch = Mathf.Clamp01(1f - boltRay / w) * Mathf.Clamp01((0.96f - r) * 3.5f);
                    // Secondary fork
                    float zig2 = 0.34f * Mathf.Cos(r * 34f - 1.2f);
                    float forkRay = Mathf.Abs(Mathf.Sin((ang + 0.52f + zig2) * 3.0f));
                    float fork = (r > 0.32f) ? Mathf.Clamp01(1f - forkRay / (w * 0.75f)) * 0.72f * Mathf.Clamp01((0.92f - r) * 4f) : 0f;
                    float core = Mathf.Exp(-r * r * 18f) * 0.88f;
                    float a = Mathf.Clamp01(Mathf.Max(branch, fork) + core) * Mathf.Clamp01((1f - r) * 6f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texElectricArc.SetPixels32(px);
            texElectricArc.Apply(false, false);
            return texElectricArc;
        }

        // Sharp swept-back V-wing Sonic Mach-Chevron for Final Boss HornetBoss dive & sweep!
        public static Texture2D GetSonicChevronVfxTex()
        {
            if (texSonicChevron) return texSonicChevron;
            const int S = 128;
            texSonicChevron = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // u: -1..1 (horizontal, tip pointing -X toward bees!), v: -1..1 (vertical wing span)
                    float u = (x - 63.5f) / 63.5f;
                    float v = Mathf.Abs((y - 63.5f) / 63.5f);
                    // Swept V-chevron: leading edge at u = -0.82 + v * 1.45
                    float lead = -0.82f + v * 1.45f;
                    float d1 = u - lead;
                    float primaryV = (d1 >= -0.05f && d1 <= 0.32f && v <= 0.92f)
                        ? Mathf.Exp(-Mathf.Pow(d1 / 0.065f, 2f)) * (1f - v * 0.45f)
                        + (d1 > 0f ? Mathf.Clamp01(1f - d1 / 0.32f) * 0.55f * (1f - v * 0.55f) : 0f)
                        : 0f;
                    // Secondary inner Mach chevron trailing behind
                    float lead2 = -0.34f + v * 1.35f;
                    float d2 = u - lead2;
                    float secondV = (d2 >= -0.04f && d2 <= 0.22f && v <= 0.72f)
                        ? Mathf.Exp(-Mathf.Pow(d2 / 0.05f, 2f)) * 0.65f * (1f - v * 0.6f)
                        : 0f;
                    float edgeFade = Mathf.Clamp01((1f - Mathf.Max(Mathf.Abs(u), v)) * 6f);
                    float a = Mathf.Clamp01(primaryV + secondV) * edgeFade;
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texSonicChevron.SetPixels32(px);
            texSonicChevron.Apply(false, false);
            return texSonicChevron;
        }

        // 3 directional curved pheromone/roar arcs for Ant Queen Boss ("Hiệu Lệnh Bầy Kiến")!
        public static Texture2D GetPheromoneArcVfxTex()
        {
            if (texPheromoneArc) return texPheromoneArc;
            const int S = 128;
            texPheromoneArc = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float ang = Mathf.Atan2(dy, dx);
                    // Forward directional roar fan (~150 deg) with 3 sharp concentric pulse arcs
                    float fanMask = Mathf.Clamp01(1f - Mathf.Abs(ang) / 1.35f);
                    fanMask = Mathf.Pow(fanMask, 0.8f);
                    float a1 = Mathf.Exp(-Mathf.Pow((r - 0.86f) / 0.042f, 2f));
                    float a2 = Mathf.Exp(-Mathf.Pow((r - 0.60f) / 0.038f, 2f)) * 0.82f;
                    float a3 = Mathf.Exp(-Mathf.Pow((r - 0.36f) / 0.034f, 2f)) * 0.62f;
                    float a = Mathf.Clamp01((a1 + a2 + a3) * fanMask) * Mathf.Clamp01((1f - r) * 8f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texPheromoneArc.SetPixels32(px);
            texPheromoneArc.Apply(false, false);
            return texPheromoneArc;
        }

        // Soft, natural circular pollen-dust cloud (NO flower petals, NO hard hex rings, NO flashy swirl!)
        public static Texture2D GetPollenDustCloudTex()
        {
            if (texPollenDust) return texPollenDust;
            const int S = 128;
            texPollenDust = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= 1f) { px[y * S + x] = new Color32(255, 255, 255, 0); continue; }
                    float u = x / (float)S, v = y / (float)S;
                    float puff = Mathf.PerlinNoise(u * 4.5f + 1.9f, v * 4.5f + 3.7f);
                    float grain = Mathf.PerlinNoise(u * 22f + 7.3f, v * 22f + 2.1f);
                    float fineSpecks = Mathf.SmoothStep(0.68f, 0.90f, Mathf.PerlinNoise(u * 38f + 11.1f, v * 38f + 5.4f));
                    float softEdge = Mathf.SmoothStep(1.0f, 0.25f, r);
                    float rimHint = Mathf.Exp(-Mathf.Pow((r - 0.86f) / 0.08f, 2f)) * 0.28f * (0.65f + 0.35f * puff);
                    float dustBody = softEdge * (0.30f + 0.36f * puff + 0.16f * grain) + fineSpecks * softEdge * 0.55f;
                    float a = Mathf.Clamp01(dustBody + rimHint) * Mathf.Clamp01((1f - r) * 4.5f);
                    px[y * S + x] = new Color32(255, 248, 224, (byte)Mathf.RoundToInt(a * 255f));
                }
            texPollenDust.SetPixels32(px);
            texPollenDust.Apply(false, false);
            return texPollenDust;
        }

        public static Texture2D GetLushMeadowGroundTex()
        {
            if (texLushMeadow) return texLushMeadow;
            const int S = 256;
            texLushMeadow = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            var px = new Color32[S * S];
            Color cDeepMoss = new Color(0.16f, 0.34f, 0.15f);
            Color cLushGrass = new Color(0.25f, 0.48f, 0.19f);
            Color cSunClover = new Color(0.34f, 0.56f, 0.22f);
            Color cRichSoil = new Color(0.28f, 0.22f, 0.14f);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S;
                    float n1 = Mathf.PerlinNoise(u * 8f + 2.1f, v * 8f + 5.3f);
                    float n2 = Mathf.PerlinNoise(u * 24f + 9.4f, v * 24f + 1.7f);
                    float n3 = Mathf.PerlinNoise(u * 56f + 3.8f, v * 56f + 7.2f);
                    Color c = Color.Lerp(cDeepMoss, cLushGrass, n1);
                    c = Color.Lerp(c, cSunClover, Mathf.SmoothStep(0.52f, 0.85f, n2) * 0.55f);
                    c = Color.Lerp(c, cRichSoil, Mathf.SmoothStep(0.68f, 0.92f, 1f - n1) * 0.42f);
                    c *= (0.90f + 0.18f * n3);
                    px[y * S + x] = new Color32((byte)Mathf.Clamp(c.r * 255f, 0, 255), (byte)Mathf.Clamp(c.g * 255f, 0, 255), (byte)Mathf.Clamp(c.b * 255f, 0, 255), 255);
                }
            texLushMeadow.SetPixels32(px);
            texLushMeadow.Apply(true, false);
            return texLushMeadow;
        }

        public static Texture2D GetRiverRippleTex()
        {
            if (texRiverRipple) return texRiverRipple;
            const int S = 128;
            texRiverRipple = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            Color cDeep = new Color(0.09f, 0.38f, 0.46f, 0.92f);
            Color cMid = new Color(0.15f, 0.58f, 0.65f, 0.88f);
            Color cFoam = new Color(0.72f, 0.95f, 0.96f, 0.94f);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S; // u across river width [0..1], v along flow
                    float bankDist = 1f - Mathf.Abs(u * 2f - 1f);
                    float wave = Mathf.PerlinNoise(u * 6f, v * 14f) * 0.6f + Mathf.PerlinNoise(u * 18f + 3f, v * 28f + 5f) * 0.4f;
                    Color c = Color.Lerp(cMid, cDeep, Mathf.Clamp01(bankDist * 1.2f));
                    float bankFoam = Mathf.SmoothStep(0.18f, 0.02f, bankDist) * 0.55f;
                    float shimmer = Mathf.SmoothStep(0.72f, 0.90f, wave) * 0.45f;
                    c = Color.Lerp(c, cFoam, Mathf.Clamp01(bankFoam + shimmer));
                    c.a = Mathf.Clamp01(bankDist * 6f) * 0.90f;
                    px[y * S + x] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), (byte)(c.a * 255f));
                }
            texRiverRipple.SetPixels32(px);
            texRiverRipple.Apply(false, false);
            return texRiverRipple;
        }

        public static Transform CreateVenomNeedleObject(Transform parent, Color glowCol, float scale = 1f)
        {
            var root = new GameObject("WindRazorDart");
            root.transform.SetParent(parent, false);

            var mainDart = new GameObject("NeedleCore");
            mainDart.transform.SetParent(root.transform, false);
            mainDart.AddComponent<MeshFilter>().sharedMesh = GetVenomNeedleMesh();
            mainDart.AddComponent<MeshRenderer>().sharedMaterial = CreateTransparentUnlitMaterial(null, glowCol, 3212);
            mainDart.transform.localScale = Vector3.one * scale;

            // Crossed luminescent wind-wake fins for dynamic silhouette
            var wake = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wake.name = "AeroWake";
            BeeKingDefs.SafeDestroy(wake.GetComponent<Collider>());
            wake.transform.SetParent(root.transform, false);
            wake.transform.localPosition = new Vector3(0f, 0f, -0.05f * scale);
            wake.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            wake.transform.localScale = new Vector3(0.32f, 0.58f, 1f) * scale;
            wake.GetComponent<Renderer>().sharedMaterial = CreateTransparentUnlitMaterial(GetStarburstVfxTex(), new Color(0.80f, 1f, 1f, 0.72f), 3208);

            return root.transform;
        }

        // Organic liquid venom droplet cluster + glowing toxic mist sheath!
        public static Transform CreateVenomDropletObject(Transform parent, Color glowCol, float scale = 1f)
        {
            var root = new GameObject("VenomDroplet");
            root.transform.SetParent(parent, false);

            var mainDrop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mainDrop.name = "LeadGlobule";
            BeeKingDefs.SafeDestroy(mainDrop.GetComponent<Collider>());
            mainDrop.transform.SetParent(root.transform, false);
            mainDrop.transform.localScale = new Vector3(0.115f, 0.105f, 0.25f) * scale;
            mainDrop.GetComponent<Renderer>().sharedMaterial = CreateTransparentUnlitMaterial(null, new Color(glowCol.r, glowCol.g, glowCol.b, 0.96f), 3214);

            var mistHalo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mistHalo.name = "ToxicMistSheath";
            BeeKingDefs.SafeDestroy(mistHalo.GetComponent<Collider>());
            mistHalo.transform.SetParent(root.transform, false);
            mistHalo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mistHalo.transform.localScale = Vector3.one * (0.44f * scale);
            mistHalo.GetComponent<Renderer>().sharedMaterial = CreateTransparentUnlitMaterial(GetSoftGlowVfxTex(), new Color(glowCol.r, glowCol.g, glowCol.b, 0.48f), 3206);

            for (int i = 0; i < 3; i++)
            {
                var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                drop.name = "TrailDrop_" + i;
                BeeKingDefs.SafeDestroy(drop.GetComponent<Collider>());
                drop.transform.SetParent(root.transform, false);
                float back = -(0.19f + i * 0.14f) * scale;
                drop.transform.localPosition = new Vector3((i % 2 == 0 ? 0.024f : -0.024f) * scale, (i == 1 ? 0.015f : -0.012f) * scale, back);
                drop.transform.localScale = new Vector3(0.072f - i * 0.016f, 0.068f - i * 0.015f, 0.13f - i * 0.025f) * scale;
                drop.GetComponent<Renderer>().sharedMaterial = CreateTransparentUnlitMaterial(null, new Color(glowCol.r, glowCol.g, glowCol.b, 0.80f - i * 0.16f), 3208 - i);
            }
            return root.transform;
        }

        // Compact natural golden pollen pellet with a gentle powdery dust halo (no flashy swirl/diamonds!)
        public static Transform CreatePollenBombObject(Transform parent, Color glowCol, float scale = 1f)
        {
            var root = new GameObject("PollenBombOrb");
            root.transform.SetParent(parent, false);

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "BombCore";
            BeeKingDefs.SafeDestroy(core.GetComponent<Collider>());
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * (0.16f * scale);
            core.GetComponent<Renderer>().sharedMaterial = CreateTransparentUnlitMaterial(null, new Color(0.93f, 0.79f, 0.34f, 0.95f), 3218);

            var dustHalo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            dustHalo.name = "PollenDustHalo";
            BeeKingDefs.SafeDestroy(dustHalo.GetComponent<Collider>());
            dustHalo.transform.SetParent(root.transform, false);
            dustHalo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            dustHalo.transform.localScale = Vector3.one * (0.36f * scale);
            dustHalo.GetComponent<Renderer>().sharedMaterial = CreateTransparentUnlitMaterial(GetPollenDustCloudTex(), new Color(0.96f, 0.87f, 0.46f, 0.56f), 3212);

            return root.transform;
        }

        public static Transform CreateFlightArrowObject(Transform parent, Color col)
        {
            var root = new GameObject("FlightArrow");
            root.transform.SetParent(parent, false);
            var tip = CreateVenomNeedleObject(root.transform, col, 1.35f);
            tip.localScale = new Vector3(3.6f, 0.55f, 2.5f);
            return root.transform;
        }

        // Clean, Weighty, Bespoke 3D Combat VFX Builder (1-2 purposeful layers per boss skill — ZERO plastic domes / counter-spin clutter!)
        public Transform CreateVfxRingObject(Transform parent, CombatVfxKind kind, Color col, bool flatXZ)
        {
            var root = new GameObject("Vfx_" + kind).transform;
            root.SetParent(parent, false);
            Quaternion planeRot = flatXZ ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;

            // 1. Pollen Mist (PollenCloud / PollenHealBurst) — soft natural circular dust
            if (kind == CombatVfxKind.PollenCloud || kind == CombatVfxKind.PollenHealBurst)
            {
                Color dustCol = new Color(0.95f, 0.86f, 0.46f, kind == CombatVfxKind.PollenCloud ? 0.54f : 0.40f);
                CreateVfxQuad(root, "PrimaryRing", planeRot, Vector3.zero, 1f, GetPollenDustCloudTex(), dustCol, 3182);
                return root;
            }

            // 2. Subtle Grounded Boss / Stronghold Footing Ring (NO dome, NO motes, NO strobing!)
            if (kind == CombatVfxKind.BossGroundRing)
            {
                CreateVfxQuad(root, "PrimaryRing", planeRot, Vector3.zero, 1f, GetTelegraphRingVfxTex(), new Color(col.r, col.g, col.b, 0.44f), 3176);
                return root;
            }

            // 3. Compact Clean Stun Halo hovering over stunned bees
            if (kind == CombatVfxKind.StunHalo)
            {
                CreateVfxQuad(root, "PrimaryRing", planeRot, Vector3.zero, 0.78f, GetTelegraphRingVfxTex(), new Color(1f, 0.90f, 0.25f, 0.88f), 3196);
                return root;
            }

            // 4. Clean Tactical Ground Telegraphs (1 sharp danger perimeter + 1 smooth inward fill disc!)
            if (kind == CombatVfxKind.AcidMortarTelegraph || kind == CombatVfxKind.GlobalStunTelegraph)
            {
                CreateVfxQuad(root, "PrimaryRing", planeRot, Vector3.zero, 1f, GetTelegraphRingVfxTex(), new Color(col.r, col.g, col.b, 0.88f), 3182);
                CreateVfxQuad(root, "ConvergeRing", planeRot, flatXZ ? new Vector3(0f, 0.015f, 0f) : new Vector3(0f, 0f, -0.015f), 0.1f, GetSoftGlowVfxTex(), new Color(col.r, col.g, col.b, 0.26f), 3180);
                return root;
            }

            // 5. Minimalist Crisp 1-Layer Micro Effects (CritSpark, BleedDrip, StrongholdAlarm, ReinforceArrival)
            if (kind == CombatVfxKind.CritSpark || kind == CombatVfxKind.BleedDrip || kind == CombatVfxKind.StrongholdAlarm || kind == CombatVfxKind.ReinforceArrival)
            {
                Texture2D microTex = kind == CombatVfxKind.CritSpark ? GetStarburstVfxTex()
                    : kind == CombatVfxKind.BleedDrip ? GetAcidSplatVfxTex()
                    : kind == CombatVfxKind.ReinforceArrival ? GetHexShieldVfxTex()
                    : GetShockwaveVfxTex();
                CreateVfxQuad(root, "PrimaryRing", planeRot, Vector3.zero, 1f, microTex, new Color(col.r, col.g, col.b, 0.92f), 3188);
                return root;
            }

            // 6. Spider Queen Boss — Pure Crisp 8-Spoke Geometric Toxic Spiderweb (ZERO circles!)
            if (kind == CombatVfxKind.SpiderWebSnare)
            {
                CreateVfxQuad(root, "PrimaryRing", planeRot, Vector3.zero, 1f, GetSpiderWebVfxTex(), new Color(col.r, col.g, col.b, 0.94f), 3186);
                CreateVfxQuad(root, "InnerBloom", planeRot, flatXZ ? new Vector3(0f, -0.012f, 0f) : new Vector3(0f, 0f, 0.012f), 0.68f, GetSoftGlowVfxTex(), new Color(0.42f, 0.10f, 0.58f, 0.30f), 3182);
                return root;
            }

            // 7. Ant Queen Boss (Skill 1) & Mortar — Organic Caustic Acid Splat + 6 Rising Liquid Acid Droplets (NO circle ring!)
            if (kind == CombatVfxKind.AcidMortarBlast)
            {
                CreateVfxQuad(root, "GroundDecal", planeRot, Vector3.zero, 0.96f, GetAcidSplatVfxTex(), new Color(col.r, col.g, col.b, 0.94f), 3184);
                if (flatXZ)
                {
                    var drops = new GameObject("AcidDrops").transform;
                    drops.SetParent(root, false);
                    var dropMat = CreateTransparentUnlitMaterial(null, Color.Lerp(col, new Color(1f, 0.85f, 0.25f), 0.35f), 3190);
                    for (int di = 0; di < 6; di++)
                    {
                        float a = di * (Mathf.PI * 2f / 6f) + 0.22f;
                        var dr = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        dr.name = "AcidDrop_" + di;
                        BeeKingDefs.SafeDestroy(dr.GetComponent<Collider>());
                        dr.transform.SetParent(drops, false);
                        dr.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.16f, 0.04f, Mathf.Sin(a) * 0.16f);
                        dr.transform.localScale = new Vector3(0.055f, 0.095f, 0.055f);
                        dr.GetComponent<Renderer>().sharedMaterial = dropMat;
                    }
                }
                return root;
            }

            // 7B. Ant Queen Boss (Skill 2: Hiệu Lệnh Đàn Kiến) — 3 Directional Rising Pheromone Sound-Wave Arcs!
            if (kind == CombatVfxKind.AntPheromoneRoar)
            {
                CreateVfxQuad(root, "PrimaryRing", flatXZ ? Quaternion.Euler(78f, 180f, 0f) : Quaternion.identity, flatXZ ? new Vector3(0f, 0.28f, 0f) : Vector3.zero, 1.0f, GetPheromoneArcVfxTex(), new Color(col.r, col.g, col.b, 0.94f), 3188);
                if (flatXZ)
                    CreateVfxQuad(root, "PheromoneEcho", Quaternion.Euler(62f, 180f, 0f), new Vector3(0f, 0.48f, 0f), 0.82f, GetPheromoneArcVfxTex(), Color.Lerp(col, Color.white, 0.30f), 3190);
                return root;
            }

            // 8. Orchid Mantis Boss — X-Crossed Diagonal 3D Mid-Air Razor Scythe Cuts (ZERO ground circle!)
            if (kind == CombatVfxKind.BossSlashRing)
            {
                Color bladeCore = Color.Lerp(col, Color.white, 0.44f);
                if (flatXZ)
                {
                    CreateVfxQuad(root, "PrimaryRing", Quaternion.Euler(52f, -20f, 0f), new Vector3(0f, 0.34f, 0f), 1.02f, GetSlashArcVfxTex(), new Color(col.r, col.g, col.b, 0.96f), 3188);
                    CreateVfxQuad(root, "SlashBlade2", Quaternion.Euler(128f, 160f, 0f), new Vector3(0f, 0.42f, 0f), 0.96f, GetSlashArcVfxTex(), new Color(bladeCore.r, bladeCore.g, bladeCore.b, 0.94f), 3192);
                }
                else
                {
                    CreateVfxQuad(root, "PrimaryRing", Quaternion.identity, Vector3.zero, 1.0f, GetSlashArcVfxTex(), new Color(col.r, col.g, col.b, 0.96f), 3188);
                }
                return root;
            }

            // 9. Stag Beetle Boss — Dark Jagged Seismic Fissure Crater + 7 Heavy Erupting Earth Rock Chunks (NO neon ring!)
            if (kind == CombatVfxKind.BeetleShockwave)
            {
                CreateVfxQuad(root, "GroundDecal", planeRot, Vector3.zero, 0.98f, GetSeismicCraterVfxTex(), new Color(col.r, col.g, col.b, 0.96f), 3184);
                if (flatXZ)
                {
                    var debris = new GameObject("EarthChunks").transform;
                    debris.SetParent(root, false);
                    var rockMat = CreateTransparentUnlitMaterial(null, new Color(0.22f, 0.16f, 0.11f, 0.96f), 3190);
                    for (int ki = 0; ki < 7; ki++)
                    {
                        float a = ki * (Mathf.PI * 2f / 7f) + 0.35f;
                        var chunk = new GameObject("Chunk_" + ki);
                        chunk.transform.SetParent(debris, false);
                        chunk.AddComponent<MeshFilter>().sharedMesh = GetSparkDiamondMesh();
                        chunk.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
                        chunk.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.20f, 0.04f, Mathf.Sin(a) * 0.20f);
                        chunk.transform.localRotation = Quaternion.Euler(ki * 37f, ki * 71f, ki * 23f);
                        float sc = (ki % 2 == 0) ? 0.13f : 0.095f;
                        chunk.transform.localScale = new Vector3(sc, sc * 0.85f, sc);
                    }
                }
                return root;
            }

            // 10. Dragonfly Boss — 3 High-Altitude Angled Aerial Razor Wind Ribbons (NOT flat on ground!)
            if (kind == CombatVfxKind.WindVortex)
            {
                Color windHi = Color.Lerp(col, Color.white, 0.48f);
                if (flatXZ)
                {
                    CreateVfxQuad(root, "PrimaryRing", Quaternion.Euler(70f, 0f, 0f), new Vector3(0f, 0.42f, 0f), 0.92f, GetVortexVfxTex(), new Color(col.r, col.g, col.b, 0.92f), 3188);
                    CreateVfxQuad(root, "WindShear2", Quaternion.Euler(112f, 65f, 0f), new Vector3(0f, 0.68f, 0f), 0.78f, GetVortexVfxTex(), new Color(windHi.r, windHi.g, windHi.b, 0.82f), 3190);
                    CreateVfxQuad(root, "WindShear3", Quaternion.Euler(84f, 130f, 0f), new Vector3(0f, 0.94f, 0f), 0.64f, GetVortexVfxTex(), new Color(windHi.r, windHi.g, windHi.b, 0.72f), 3192);
                }
                else
                {
                    CreateVfxQuad(root, "PrimaryRing", Quaternion.identity, Vector3.zero, 0.92f, GetVortexVfxTex(), new Color(col.r, col.g, col.b, 0.92f), 3188);
                }
                return root;
            }

            // 11. Final Boss HornetBoss (Skill 1: "Lôi Đình Đế Vương") — Forked Electric Ground Arcs + 5 Sky-to-Ground Jagged Lightning Bolts!
            if (kind == CombatVfxKind.GlobalStunStorm)
            {
                CreateVfxQuad(root, "PrimaryRing", planeRot, flatXZ ? new Vector3(0f, 0.03f, 0f) : Vector3.zero, 1f, GetElectricArcVfxTex(), new Color(1f, 0.88f, 0.30f, 0.98f), 3190);
                if (flatXZ)
                {
                    var bolts = new GameObject("LightningBolts").transform;
                    bolts.SetParent(root, false);
                    var boltMat = CreateTransparentUnlitMaterial(null, new Color(1f, 0.97f, 0.68f, 0.98f), 3196);
                    Vector3[] offsets =
                    {
                        Vector3.zero,
                        new Vector3(-0.34f, 0f,  0.18f),
                        new Vector3(-0.26f, 0f, -0.20f),
                        new Vector3(-0.14f, 0f,  0.28f),
                        new Vector3( 0.18f, 0f, -0.14f)
                    };
                    for (int bi = 0; bi < offsets.Length; bi++)
                    {
                        var bolt = new GameObject("Bolt_" + bi);
                        bolt.transform.SetParent(bolts, false);
                        bolt.AddComponent<MeshFilter>().sharedMesh = GetLightningBoltMesh();
                        bolt.AddComponent<MeshRenderer>().sharedMaterial = boltMat;
                        bolt.transform.localPosition = offsets[bi];
                        bolt.transform.localRotation = Quaternion.Euler(0f, bi * 77f, 0f);
                        float bScale = bi == 0 ? 0.68f : 0.48f;
                        bolt.transform.localScale = new Vector3(bScale * 0.72f, bScale, bScale * 0.72f);
                    }
                }
                return root;
            }

            // 12. Final Boss HornetBoss (Skill 2 & 3: Imperial Dive / Golden Venom Sweep) — Swept-Back V-Wing Sonic Chevron + Ember Streaks!
            if (kind == CombatVfxKind.HornetImperialDive)
            {
                CreateVfxQuad(root, "PrimaryRing", flatXZ ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity, flatXZ ? new Vector3(0f, 0.30f, 0f) : Vector3.zero, 1.05f, GetSonicChevronVfxTex(), new Color(col.r, col.g, col.b, 0.96f), 3190);
                if (flatXZ)
                {
                    CreateVfxQuad(root, "DiveCore", Quaternion.Euler(90f, 0f, 0f), new Vector3(0f, 0.42f, 0f), 0.78f, GetSonicChevronVfxTex(), new Color(1f, 0.92f, 0.48f, 0.90f), 3192);
                }
                return root;
            }

            // Fallback: 1 clean shockwave ring
            CreateVfxQuad(root, "PrimaryRing", planeRot, Vector3.zero, 1f, GetShockwaveVfxTex(), new Color(col.r, col.g, col.b, 0.90f), 3186);
            return root;
        }

        static GameObject CreateVfxQuad(Transform parent, string name, Quaternion rot, Vector3 pos, float scale, Texture2D tex, Color col, int renderQueue)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            BeeKingDefs.SafeDestroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = rot;
            q.transform.localScale = Vector3.one * scale;
            q.GetComponent<Renderer>().sharedMaterial = CreateTransparentUnlitMaterial(tex, col, renderQueue);
            return q;
        }

        public static void SyncMultiLayerVfx(Transform vfxRoot, CombatVfxKind kind, Color baseCol, float normalizedAge, float worldDiameter, bool flatXZ)
        {
            if (!vfxRoot) return;
            float u = Mathf.Clamp01(normalizedAge);

            float snapIn = Mathf.Clamp01(u / 0.14f);
            float easeOutExpo = 1f - Mathf.Pow(1f - u, 3.2f);
            float punchFade = u < 0.14f ? snapIn : Mathf.Clamp01(1f - Mathf.Pow((u - 0.14f) / 0.86f, 1.5f));

            // 1. Subtle Idle Boss / Stronghold Ground Ring
            if (kind == CombatVfxKind.BossGroundRing)
            {
                vfxRoot.localScale = Vector3.one * worldDiameter;
                var pr = vfxRoot.Find("PrimaryRing");
                if (pr)
                {
                    pr.localRotation = flatXZ ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
                    var mr = pr.GetComponent<Renderer>();
                    if (mr && mr.sharedMaterial) mr.sharedMaterial.color = baseCol;
                }
                return;
            }

            // 2. Clean Tactical Telegraphs (smooth steady ring + expanding fill disc toward detonation)
            if (kind == CombatVfxKind.AcidMortarTelegraph || kind == CombatVfxKind.GlobalStunTelegraph)
            {
                vfxRoot.localScale = Vector3.one * worldDiameter;
                var pr = vfxRoot.Find("PrimaryRing");
                if (pr)
                {
                    var mr = pr.GetComponent<Renderer>();
                    if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(baseCol.r, baseCol.g, baseCol.b, 0.86f);
                }
                var conv = vfxRoot.Find("ConvergeRing");
                if (conv)
                {
                    float fillScale = Mathf.Lerp(0.18f, 0.95f, u);
                    conv.localScale = Vector3.one * fillScale;
                    var mr = conv.GetComponent<Renderer>();
                    if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(baseCol.r, baseCol.g, baseCol.b, Mathf.Lerp(0.14f, 0.34f, u));
                }
                return;
            }

            // 3. Stun Halo & Pollen Mist
            if (kind == CombatVfxKind.StunHalo)
            {
                vfxRoot.localScale = Vector3.one * worldDiameter;
                var pr = vfxRoot.Find("PrimaryRing");
                if (pr) pr.localRotation = flatXZ ? Quaternion.Euler(90f, u * 360f, 0f) : Quaternion.Euler(0f, 0f, u * 360f);
                return;
            }
            if (kind == CombatVfxKind.PollenCloud || kind == CombatVfxKind.PollenHealBurst)
            {
                float pScale = Mathf.Lerp(0.55f, 1.02f, Mathf.Sin(u * Mathf.PI * 0.5f));
                float pFade = Mathf.Clamp01(Mathf.Sin(Mathf.Pow(u, 0.65f) * Mathf.PI) * 1.25f);
                vfxRoot.localScale = Vector3.one * (worldDiameter * pScale);
                var pr = vfxRoot.Find("PrimaryRing");
                if (pr)
                {
                    pr.localRotation = flatXZ ? Quaternion.Euler(90f, u * 18f, 0f) : Quaternion.Euler(0f, 0f, u * 18f);
                    var mr = pr.GetComponent<Renderer>();
                    if (mr && mr.sharedMaterial)
                        mr.sharedMaterial.color = new Color(0.95f, 0.86f, 0.46f, (kind == CombatVfxKind.PollenCloud ? 0.52f : 0.38f) * pFade);
                }
                return;
            }

            // 4. Bespoke High-Impact Boss & Combat VFX Animations
            float rootScale = kind == CombatVfxKind.GlobalStunStorm
                ? Mathf.Lerp(0.24f, 1.08f, easeOutExpo)
                : kind == CombatVfxKind.BossSlashRing
                    ? Mathf.Lerp(0.76f, 1.12f, easeOutExpo)
                    : kind == CombatVfxKind.HornetImperialDive
                        ? Mathf.Lerp(0.50f, 1.18f, easeOutExpo)
                        : kind == CombatVfxKind.AntPheromoneRoar
                            ? Mathf.Lerp(0.38f, 1.16f, easeOutExpo)
                            : kind == CombatVfxKind.SpiderWebSnare
                                ? Mathf.Lerp(0.32f, 1.02f, Mathf.Clamp01(u / 0.16f))
                                : kind == CombatVfxKind.BeetleShockwave || kind == CombatVfxKind.AcidMortarBlast
                                    ? 1.0f
                                    : Mathf.Lerp(0.35f, 1.12f, easeOutExpo);

            vfxRoot.localScale = Vector3.one * (worldDiameter * rootScale);

            var primary = vfxRoot.Find("PrimaryRing");
            if (primary)
            {
                if (kind == CombatVfxKind.BossSlashRing)
                {
                    float sweep = Mathf.Lerp(-75f, 105f, easeOutExpo);
                    primary.localRotation = flatXZ ? Quaternion.Euler(52f, sweep, 0f) : Quaternion.Euler(0f, 0f, sweep);
                }
                else if (kind == CombatVfxKind.WindVortex)
                {
                    float whip = u * 480f;
                    primary.localRotation = flatXZ ? Quaternion.Euler(70f, whip, 0f) : Quaternion.Euler(0f, 0f, whip);
                }
                else if (kind == CombatVfxKind.HornetImperialDive)
                {
                    primary.localRotation = flatXZ ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
                    primary.localPosition = flatXZ ? new Vector3(-u * 0.24f, 0.30f, 0f) : Vector3.zero;
                }
                else if (kind == CombatVfxKind.AntPheromoneRoar)
                {
                    primary.localRotation = flatXZ ? Quaternion.Euler(78f, 180f, 0f) : Quaternion.identity;
                    primary.localPosition = flatXZ ? new Vector3(-u * 0.14f, 0.24f + u * 0.18f, 0f) : Vector3.zero;
                }
                else if (kind == CombatVfxKind.GlobalStunStorm)
                {
                    // Forked electric ground arcs snap sharply without rotating smoothly like a circle!
                    primary.localRotation = flatXZ ? Quaternion.Euler(90f, (Mathf.Floor(u * 6f) % 2f) * 28f, 0f) : Quaternion.identity;
                }
                else if (kind == CombatVfxKind.SpiderWebSnare)
                {
                    primary.localRotation = flatXZ ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
                }
                else if (kind == CombatVfxKind.CritSpark)
                {
                    primary.localRotation = flatXZ ? Quaternion.Euler(90f, 45f, 0f) : Quaternion.Euler(0f, 0f, 45f);
                }
                else
                {
                    primary.localRotation = flatXZ ? Quaternion.Euler(90f, u * 35f, 0f) : Quaternion.Euler(0f, 0f, u * 35f);
                }

                var mr = primary.GetComponent<Renderer>();
                if (mr && mr.sharedMaterial)
                {
                    float whiteFlash = u < 0.16f ? (1f - u / 0.16f) * 0.45f : 0f;
                    Color c = Color.Lerp(baseCol, Color.white, whiteFlash);
                    float alpha = kind == CombatVfxKind.SpiderWebSnare
                        ? (u < 0.72f ? 0.92f : Mathf.Lerp(0.92f, 0f, (u - 0.72f) / 0.28f))
                        : 0.94f * punchFade;
                    mr.sharedMaterial.color = new Color(c.r, c.g, c.b, alpha);
                }
            }

            // Grounded Impact Decal (Seismic Crater / Caustic Acid Splat)
            var decal = vfxRoot.Find("GroundDecal");
            if (decal)
            {
                float dSnap = Mathf.Lerp(0.45f, 1.0f, Mathf.Clamp01(u / 0.12f));
                decal.localScale = Vector3.one * (dSnap * 0.96f);
                float dAlpha = u < 0.58f ? 0.94f : Mathf.Lerp(0.94f, 0f, (u - 0.58f) / 0.42f);
                var mr = decal.GetComponent<Renderer>();
                if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(baseCol.r, baseCol.g, baseCol.b, dAlpha);
            }

            // Rising Liquid Acid Splatter Droplets for Ant Queen Boss!
            var acidDrops = vfxRoot.Find("AcidDrops");
            if (acidDrops)
            {
                float au = Mathf.Clamp01(u / 0.65f);
                float arcY = Mathf.Max(0f, 4f * au * (1f - au)) * 0.34f;
                float outR = Mathf.Lerp(0.14f, 0.42f, au);
                float aFade = 1f - au;
                Color dc = Color.Lerp(baseCol, new Color(1f, 0.85f, 0.25f), 0.35f);
                for (int di = 0; di < acidDrops.childCount; di++)
                {
                    float a = di * (Mathf.PI * 2f / Mathf.Max(1, acidDrops.childCount)) + 0.22f;
                    var dr = acidDrops.GetChild(di);
                    dr.localPosition = new Vector3(Mathf.Cos(a) * outR, 0.04f + arcY * (0.75f + (di % 2) * 0.40f), Mathf.Sin(a) * outR);
                    var mr = dr.GetComponent<Renderer>();
                    if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(dc.r, dc.g, dc.b, aFade * 0.92f);
                }
            }

            // Second Pheromone Wave Echo for Ant Queen Boss
            var phEcho = vfxRoot.Find("PheromoneEcho");
            if (phEcho)
            {
                phEcho.localPosition = new Vector3(-u * 0.24f, 0.44f + u * 0.24f, 0f);
                Color pc = Color.Lerp(baseCol, Color.white, 0.30f);
                var mr = phEcho.GetComponent<Renderer>();
                if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(pc.r, pc.g, pc.b, 0.82f * punchFade);
            }

            // Second X-Crossed Diagonal Scythe Slash for Mantis Boss
            var slash2 = vfxRoot.Find("SlashBlade2");
            if (slash2)
            {
                float sweep2 = Mathf.Lerp(175f, -5f, easeOutExpo);
                slash2.localRotation = Quaternion.Euler(128f, sweep2, 0f);
                Color c2 = Color.Lerp(baseCol, Color.white, 0.45f);
                var mr = slash2.GetComponent<Renderer>();
                if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(c2.r, c2.g, c2.b, 0.92f * punchFade);
            }

            // Mid-Air Angled Wind-Shear Ribbons for Dragonfly Boss
            var wind2 = vfxRoot.Find("WindShear2");
            if (wind2)
            {
                wind2.localRotation = Quaternion.Euler(112f, u * 560f + 65f, 0f);
                wind2.localPosition = new Vector3(0f, 0.62f + u * 0.16f, 0f);
                Color cw = Color.Lerp(baseCol, Color.white, 0.48f);
                var mr = wind2.GetComponent<Renderer>();
                if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(cw.r, cw.g, cw.b, 0.80f * punchFade);
            }
            var wind3 = vfxRoot.Find("WindShear3");
            if (wind3)
            {
                wind3.localRotation = Quaternion.Euler(84f, -u * 500f + 130f, 0f);
                wind3.localPosition = new Vector3(0f, 0.88f + u * 0.22f, 0f);
                Color cw = Color.Lerp(baseCol, Color.white, 0.55f);
                var mr = wind3.GetComponent<Renderer>();
                if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(cw.r, cw.g, cw.b, 0.68f * punchFade);
            }

            // Inner Sonic Dive Core for Final Boss HornetBoss
            var diveCore = vfxRoot.Find("DiveCore");
            if (diveCore)
            {
                diveCore.localPosition = new Vector3(-u * 0.34f, 0.42f, 0f);
                var mr = diveCore.GetComponent<Renderer>();
                if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(1f, 0.92f, 0.48f, 0.88f * punchFade);
            }

            // Subtle dark-violet core shadow under SpiderWebSnare
            var bloom = vfxRoot.Find("InnerBloom");
            if (bloom)
            {
                float bAlpha = u < 0.72f ? 0.30f : Mathf.Lerp(0.30f, 0f, (u - 0.72f) / 0.28f);
                var mr = bloom.GetComponent<Renderer>();
                if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(0.42f, 0.10f, 0.58f, bAlpha);
            }

            // Real Parabolic Gravity Earth Debris for Stag Beetle Quake!
            var chunks = vfxRoot.Find("EarthChunks");
            if (chunks)
            {
                float cu = Mathf.Clamp01(u / 0.72f);
                float arcY = Mathf.Max(0f, 4f * cu * (1f - cu)) * 0.32f;
                float outR = Mathf.Lerp(0.18f, 0.48f, cu);
                float cFade = u < 0.55f ? 0.95f : Mathf.Lerp(0.95f, 0f, (u - 0.55f) / 0.45f);
                for (int ci = 0; ci < chunks.childCount; ci++)
                {
                    float a = ci * (Mathf.PI * 2f / Mathf.Max(1, chunks.childCount)) + 0.35f;
                    var ch = chunks.GetChild(ci);
                    ch.localPosition = new Vector3(Mathf.Cos(a) * outR, 0.03f + arcY * (0.75f + (ci % 2) * 0.35f), Mathf.Sin(a) * outR);
                    ch.localRotation = Quaternion.Euler(cu * 240f + ci * 40f, ci * 71f, cu * 180f);
                    var mr = ch.GetComponent<Renderer>();
                    if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(0.24f, 0.18f, 0.13f, cFade);
                }
            }

            // Sharp Jagged Lightning Strike Flash for Final Boss HornetBoss
            var bolts = vfxRoot.Find("LightningBolts");
            if (bolts)
            {
                float bu = Mathf.Clamp01(u / 0.36f);
                bool showBolts = bu < 0.99f;
                if (bolts.gameObject.activeSelf != showBolts) bolts.gameObject.SetActive(showBolts);
                if (showBolts)
                {
                    float flicker = bu < 0.25f ? 1.0f : (Mathf.Sin(bu * 36f) > -0.2f ? (1f - bu) * 1.15f : 0.25f * (1f - bu));
                    float boltAlpha = Mathf.Clamp01(flicker);
                    for (int bi = 0; bi < bolts.childCount; bi++)
                    {
                        var mr = bolts.GetChild(bi).GetComponent<Renderer>();
                        if (mr && mr.sharedMaterial) mr.sharedMaterial.color = new Color(1f, 0.96f, 0.66f, boltAlpha);
                    }
                }
            }
        }

        public GameObject GetRoomActivePrefab(RoomType room)
        {
            int idx = (int)room - 1;
            if (roomActivePrefabs != null && idx >= 0 && idx < roomActivePrefabs.Length && roomActivePrefabs[idx]) return roomActivePrefabs[idx];
            if (room == RoomType.BeeQuarters) return roomActivePrefabs.Length > 2 && roomActivePrefabs[2] ? roomActivePrefabs[2] : combCellPrefab;
            if (room == RoomType.HealingChamber) return roomActivePrefabs.Length > 3 && roomActivePrefabs[3] ? roomActivePrefabs[3] : combCellPrefab;
            return combCellPrefab;
        }

        public GameObject GetRoomBuildingPrefab(RoomType room)
        {
            int idx = (int)room - 1;
            if (roomBuildingPrefabs != null && idx >= 0 && idx < roomBuildingPrefabs.Length && roomBuildingPrefabs[idx]) return roomBuildingPrefabs[idx];
            return roomBuildingPrefabs != null && roomBuildingPrefabs.Length > 2 && roomBuildingPrefabs[2] ? roomBuildingPrefabs[2] : combCellPrefab;
        }

        public Transform InstantiateCombatBee(BeeRole role, Transform parent, Vector3 localPos, float width, Quaternion extraLocalRot)
        {
            var prefab = GetBeePrefab(role);
            bool usesBespoke = IsBespokeForwardBee(role) && prefab != null && prefab.name.Contains("Bee_Venom") ||
                               (prefab != null && (prefab.name.Contains("Bee_Armor") || prefab.name.Contains("Bee_Wind") || prefab.name.Contains("Bee_Pollen")));
            Quaternion artRot = usesBespoke ? extraLocalRot : (extraLocalRot * BeeForwardCorrection);
            return InstantiateNormalized(prefab, parent, localPos, width, artRot);
        }

        public GameObject GetMutationPrefab(MutationId id)
        {
            int idx = (int)id - 1;
            return idx >= 0 && idx < mutationPrefabs.Length ? mutationPrefabs[idx] : null;
        }

        public GameObject GetFlowerPrefab(NodeId node, int stage)
        {
            stage = Mathf.Clamp(stage, 0, 2);
            return node switch
            {
                NodeId.Wildflower => wildflowerStages[stage],
                NodeId.PumpkinTrellis => pumpkinStages[stage],
                NodeId.LonganGrove => longanStages[stage],
                NodeId.PomeloOrchard => pomeloStages[stage],
                NodeId.LycheeGarden => lycheeStages[stage],
                NodeId.SunlitOrchard => wildflowerStages[stage],
                _ => null
            };
        }

        static readonly System.Collections.Generic.Dictionary<Material, Material> painterlyMatCache = new System.Collections.Generic.Dictionary<Material, Material>();

        // =========================================================================
        // Phong Cách A · Cổ Tích Gốm Sáp & Rừng Gió (Stylized Painterly Wax-Ceramic)
        // Unifies EVERY 3D species, boss, hive core, tree, rock, and flower under ONE
        // warm satin-wax & matte hand-painted forest material language!
        // =========================================================================
        public static void HarmonizePainterlyWaxStyle(GameObject root, bool isCreature)
        {
            if (!root) return;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                if (!r) continue;
                var mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (!src) continue;
                    // Skip transparent VFX/wing/water/sprite shaders so translucent wings & glow stay luminous
                    if (src.renderQueue >= 2900 || (src.HasProperty("_Surface") && src.GetFloat("_Surface") >= 0.5f)) continue;
                    if (src.shader && (src.shader.name.Contains("Unlit") || src.shader.name.Contains("Sprites") || src.shader.name.Contains("Particles"))) continue;

                    if (!painterlyMatCache.TryGetValue(src, out var dst) || !dst)
                    {
                        dst = new Material(src) { name = src.name + "_PainterlyWax" };
                        bool isGoldTrim = src.name.IndexOf("Gold", StringComparison.OrdinalIgnoreCase) >= 0
                                       || src.name.IndexOf("Crown", StringComparison.OrdinalIgnoreCase) >= 0
                                       || src.name.IndexOf("Royal", StringComparison.OrdinalIgnoreCase) >= 0;

                        if (dst.HasProperty("_Smoothness"))
                        {
                            float curS = dst.GetFloat("_Smoothness");
                            float targetS = isCreature
                                ? (isGoldTrim ? Mathf.Clamp(curS, 0.52f, 0.68f) : Mathf.Clamp(curS, 0.34f, 0.52f))
                                : Mathf.Clamp(curS, 0.14f, 0.28f);
                            dst.SetFloat("_Smoothness", targetS);
                        }
                        if (dst.HasProperty("_Metallic"))
                        {
                            float curM = dst.GetFloat("_Metallic");
                            float targetM = isCreature
                                ? (isGoldTrim ? Mathf.Clamp(curM, 0.35f, 0.52f) : Mathf.Clamp(curM, 0.0f, 0.18f))
                                : 0.0f;
                            dst.SetFloat("_Metallic", targetM);
                        }
                        if (dst.HasProperty("_BaseColor"))
                        {
                            Color bc = dst.GetColor("_BaseColor");
                            Color warmGlaze = isCreature
                                ? new Color(Mathf.Min(1f, bc.r * 1.03f), Mathf.Min(1f, bc.g * 1.00f), bc.b * 0.94f, bc.a)
                                : new Color(Mathf.Min(1f, bc.r * 1.02f), Mathf.Min(1f, bc.g * 1.01f), bc.b * 0.93f, bc.a);
                            dst.SetColor("_BaseColor", Color.Lerp(bc, warmGlaze, 0.40f));
                        }
                        painterlyMatCache[src] = dst;
                    }
                    if (mats[i] != dst) { mats[i] = dst; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        public static Transform InstantiateNormalized(GameObject prefab, Transform parent, Vector3 localPos, float targetWidth, Quaternion localRot, bool alignBottomToZero = false)
        {
            if (!prefab) return null;
            var holder = new GameObject(prefab.name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = localPos;
            var art = Instantiate(prefab, holder, false);
            art.transform.localPosition = Vector3.zero;
            art.transform.localRotation = localRot;

            foreach (var rb in art.GetComponentsInChildren<Rigidbody>(true)) BeeKingDefs.SafeDestroy(rb);
            foreach (var col in art.GetComponentsInChildren<Collider>(true)) BeeKingDefs.SafeDestroy(col);

            foreach (var lod in art.GetComponentsInChildren<LODGroup>(true))
                if (lod && lod.enabled && lod.gameObject.activeInHierarchy) lod.ForceLOD(0);
            bool isCreature = !alignBottomToZero
                || prefab.name.IndexOf("Bee", StringComparison.OrdinalIgnoreCase) >= 0
                || prefab.name.IndexOf("Enemy", StringComparison.OrdinalIgnoreCase) >= 0
                || prefab.name.IndexOf("Ant", StringComparison.OrdinalIgnoreCase) >= 0
                || prefab.name.IndexOf("Spider", StringComparison.OrdinalIgnoreCase) >= 0
                || prefab.name.IndexOf("Hornet", StringComparison.OrdinalIgnoreCase) >= 0
                || prefab.name.IndexOf("Mantis", StringComparison.OrdinalIgnoreCase) >= 0
                || prefab.name.IndexOf("Beetle", StringComparison.OrdinalIgnoreCase) >= 0
                || prefab.name.IndexOf("Dragonfly", StringComparison.OrdinalIgnoreCase) >= 0
                || prefab.name.IndexOf("Core", StringComparison.OrdinalIgnoreCase) >= 0;
            HarmonizePainterlyWaxStyle(art, isCreature);

            var renderers = art.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = new Bounds();
                bool first = true;
                foreach (var r in renderers)
                {
                    Bounds local = r.localBounds;
                    for (int j = 0; j < 8; j++)
                    {
                        Vector3 sign = new Vector3((j & 1) == 0 ? -1 : 1, (j & 2) == 0 ? -1 : 1, (j & 4) == 0 ? -1 : 1);
                        Vector3 v = holder.InverseTransformPoint(r.transform.TransformPoint(local.center + Vector3.Scale(local.extents, sign)));
                        if (first) { bounds = new Bounds(v, Vector3.zero); first = false; }
                        else bounds.Encapsulate(v);
                    }
                }
                float maxDim = Mathf.Max(0.001f, Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)));
                float scale = targetWidth / maxDim;
                art.transform.localScale *= scale;
                float yAnchor = alignBottomToZero ? bounds.min.y : bounds.center.y;
                art.transform.localPosition -= new Vector3(bounds.center.x, yAnchor, bounds.center.z) * scale;
            }
            foreach (var lod in art.GetComponentsInChildren<LODGroup>(true))
                if (lod && lod.enabled && lod.gameObject.activeInHierarchy) lod.ForceLOD(0);
            return holder;
        }

        public static Material CreateTransparentUnlitMaterial(Texture2D tex, Color color, int queue = 3050)
        {
            var sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = new Material(sh);
            if (tex)
            {
                m.mainTexture = tex;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            }
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.renderQueue = queue;
            return m;
        }

        public static void TryCrossFade(Animator anim, string stateName, float fadeSeconds = 0.08f)
        {
            if (!anim || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null || anim.layerCount <= 0 || string.IsNullOrEmpty(stateName))
                return;
            int hash = Animator.StringToHash(stateName);
            if (!anim.HasState(0, hash)) return;
            if (anim.IsInTransition(0)) return;
            if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == hash) return;
            anim.CrossFade(hash, fadeSeconds, 0);
        }
    }
}
