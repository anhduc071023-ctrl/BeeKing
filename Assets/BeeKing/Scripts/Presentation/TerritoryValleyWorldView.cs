using System.Collections.Generic;
using UnityEngine;
using BeeKing.Data;
using BeeKing.Simulation;

namespace BeeKing.Presentation
{
    public sealed class TerritoryValleyWorldView : MonoBehaviour
    {
        public BeeKingAssetRegistry registry;
        public Camera valleyCamera;
        public Transform worldRoot;

        public Vector3 CameraFocus { get; private set; } = new Vector3(-2.5f, 0f, 0.5f);
        public float OrthoSize { get; private set; } = 13.5f;
        public NodeId SelectedNode { get; private set; } = NodeId.MotherHive;

        readonly Dictionary<NodeId, Transform> nodeAnchors = new Dictionary<NodeId, Transform>();
        readonly Dictionary<NodeId, GameObject> nodeModels = new Dictionary<NodeId, GameObject>();
        readonly Dictionary<NodeId, int> prevFlowerStage = new Dictionary<NodeId, int>();
        readonly Dictionary<NodeId, GameObject> nodeStrongholdRings = new Dictionary<NodeId, GameObject>();
        readonly Dictionary<NodeId, GameObject> nodeHollowGreenRings = new Dictionary<NodeId, GameObject>();
        readonly Dictionary<NodeId, GameObject> nodeBlightPatches = new Dictionary<NodeId, GameObject>();
        readonly Dictionary<NodeId, GameObject> nodeBloomGardens = new Dictionary<NodeId, GameObject>();
        readonly Dictionary<NodeId, float> nodeBloomAnimAge = new Dictionary<NodeId, float>();
        readonly Dictionary<NodeId, GameObject> nodeBloomWaveRings = new Dictionary<NodeId, GameObject>();
        readonly HashSet<NodeId> pendingWaveNodes = new HashSet<NodeId>();
        readonly Dictionary<NodeId, GameObject> nodeMiniBossModels = new Dictionary<NodeId, GameObject>();
        readonly Dictionary<NodeId, Light> nodeNightLanterns = new Dictionary<NodeId, Light>();

        readonly Dictionary<string, Transform> squadVisuals = new Dictionary<string, Transform>();
        readonly Dictionary<string, LineRenderer> squadFlightLines = new Dictionary<string, LineRenderer>();
        readonly Dictionary<string, Transform> threatVisuals = new Dictionary<string, Transform>();
        readonly Dictionary<string, LineRenderer> threatRaidLines = new Dictionary<string, LineRenderer>();
        readonly Dictionary<string, Transform> threatRaidArrows = new Dictionary<string, Transform>();
        readonly List<LineRenderer> routeLines = new List<LineRenderer>();

        public struct VisibleRaidMarker
        {
            public Vector3 worldPos;
            public string originNameVi;
            public string targetNameVi;
            public int etaSeconds;
            public NodeId targetColony;
        }
        public readonly List<VisibleRaidMarker> VisibleActiveRaids = new List<VisibleRaidMarker>();
        readonly List<Transform> ambientPollenMotes = new List<Transform>();
        readonly List<Vector3> ambientMoteAnchors = new List<Vector3>();
        readonly List<Material> riverFlowMats = new List<Material>();

        const int FogTexW = 160;
        const int FogTexH = 112;
        float fogWorldCenterX = 0f;
        float fogWorldCenterZ = 0f;
        float fogWorldSpanX = 132f;
        float fogWorldSpanZ = 96f;

        GameObject fullMapFogPlane;
        Texture2D fogTexture;
        Color32[] fogPixels;
        float[] clearedMask;
        float[] mistNoise;
        float fogUpdateTimer;

        GameObject bossDiveRing;
        GameObject silkWebOverlay;
        GameObject questWayfinderRing;
        Transform showcaseActor;
        NodeId questTargetNode = NodeId.Wildflower;
        int builtForChapter = -1;
        int builtForSeed = int.MinValue;
        GameMode builtForMode = (GameMode)(-1);

        Material valleyFloorMat;
        Light valleySunLight;
        Light valleyNightRimLight;
        public float CurrentSunrise01 { get; private set; }

        // Chapter 6 Finale: Ancient Tree Blooming & Dawn Sunrise Sequence ("Cây Cổ Thụ Thanh Tẩy & Bình Minh")
        public bool IsAncientTreeFinaleActive { get; private set; }
        public float FinaleProgress01 => Mathf.Clamp01(finaleElapsed / 5.2f);
        float finaleElapsed;
        GameObject finaleRoot;
        Transform finaleNectarOrb;
        Transform finaleFlowerRing;
        readonly List<Transform> finaleWaveRings = new List<Transform>();
        readonly List<Transform> finalePetals = new List<Transform>();
        readonly List<Vector3> finalePetalBase = new List<Vector3>();
        Vector3 finaleStartPos;
        Vector3 finaleTreePos;

        public void Initialize(BeeKingAssetRegistry reg, Camera cam)
        {
            registry = reg;
            valleyCamera = cam;
            if (!worldRoot)
            {
                var go = new GameObject("TerritoryValleyWorld");
                go.transform.SetParent(transform, false);
                worldRoot = go.transform;
            }
            EnsureFogBuffers();
            BuildValleyEnvironment(1, 0, GameMode.Campaign, null);
        }

        void EnsureFogBuffers()
        {
            if (fogPixels == null || fogPixels.Length != FogTexW * FogTexH)
            {
                fogPixels = new Color32[FogTexW * FogTexH];
                clearedMask = new float[FogTexW * FogTexH];
                mistNoise = new float[FogTexW * FogTexH];
                for (int y = 0; y < FogTexH; y++)
                {
                    for (int x = 0; x < FogTexW; x++)
                    {
                        float nx = x / (float)FogTexW;
                        float ny = y / (float)FogTexH;
                        float n = Mathf.PerlinNoise(nx * 6.5f + 1.3f, ny * 5.2f + 2.7f) * 0.65f +
                                  Mathf.PerlinNoise(nx * 14f + 7.1f, ny * 11f + 4.9f) * 0.35f;
                        mistNoise[y * FogTexW + x] = n;
                    }
                }
            }
            if (!fogTexture)
            {
                fogTexture = new Texture2D(FogTexW, FogTexH, TextureFormat.RGBA32, false)
                {
                    name = "FullMapFogOfWarTex",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
            }
        }

        Vector3 NodePos(NodeId id) => BeeKingDefs.GetNodeWorldPos(id, Mathf.Clamp(builtForChapter < 1 ? 1 : builtForChapter, 1, 6), builtForSeed == int.MinValue ? 0 : builtForSeed, builtForMode == (GameMode)(-1) ? GameMode.Campaign : builtForMode);

        void BuildValleyEnvironment(int chapter, int seed, GameMode mode, BeeKingSimulation sim)
        {
            builtForChapter = Mathf.Clamp(chapter, 1, 6);
            builtForSeed = seed;
            builtForMode = mode;
            bool isSandbox = BeeKingDefs.IsSandboxMode(mode);
            fogWorldCenterX = 0f;
            fogWorldCenterZ = 0f;
            fogWorldSpanX = isSandbox ? 184f : 132f;
            fogWorldSpanZ = isSandbox ? 136f : 96f;

            EnsureFogBuffers();
            System.Array.Clear(clearedMask, 0, clearedMask.Length);

            for (int i = worldRoot.childCount - 1; i >= 0; i--) BeeKingDefs.SafeDestroy(worldRoot.GetChild(i).gameObject);
            nodeAnchors.Clear(); nodeModels.Clear(); prevFlowerStage.Clear();
            nodeStrongholdRings.Clear(); nodeHollowGreenRings.Clear(); nodeBlightPatches.Clear(); nodeBloomGardens.Clear(); nodeBloomAnimAge.Clear(); nodeBloomWaveRings.Clear();
            nodeMiniBossModels.Clear(); nodeNightLanterns.Clear(); routeLines.Clear();
            finaleRoot = null; finaleNectarOrb = null; finaleFlowerRing = null; finaleWaveRings.Clear(); finalePetals.Clear(); finalePetalBase.Clear(); IsAncientTreeFinaleActive = false;
            valleyFloorMat = null; valleySunLight = null; valleyNightRimLight = null; CurrentSunrise01 = 0f;
            squadVisuals.Clear(); squadFlightLines.Clear(); threatVisuals.Clear(); threatRaidLines.Clear(); threatRaidArrows.Clear(); VisibleActiveRaids.Clear();
            ambientPollenMotes.Clear(); ambientMoteAnchors.Clear(); riverFlowMats.Clear();
            bossDiveRing = null; silkWebOverlay = null; questWayfinderRing = null; showcaseActor = null; fullMapFogPlane = null;

            bool isNight = !isSandbox && BeeKingDefs.IsNightChapter(builtForChapter);
            if (valleyCamera)
                valleyCamera.backgroundColor = isNight ? new Color(0.035f, 0.055f, 0.125f) : new Color(0.12f, 0.22f, 0.16f);

            BeeKingDefs.GetChapterMapTheme(builtForChapter, out _, out Color groundTint, out Color sunTint);

            // 1. Lush Textured Meadow Valley Floor (Sunlit Emerald Day OR Moonlit Midnight-Jade Night!)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ValleyGround";
            floor.transform.SetParent(worldRoot, false);
            floor.transform.position = new Vector3(fogWorldCenterX, -0.15f, fogWorldCenterZ);
            floor.transform.localScale = new Vector3(fogWorldSpanX, 0.3f, fogWorldSpanZ);
            var litSh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var meadowMat = new Material(litSh) { name = "ValleyMeadowGroundMat" };
            Color lushTint = isNight
                ? new Color(0.28f, 0.39f, 0.54f)
                : Color.Lerp(new Color(0.84f, 0.94f, 0.78f), groundTint, 0.25f);
            meadowMat.mainTexture = BeeKingAssetRegistry.GetLushMeadowGroundTex();
            meadowMat.mainTextureScale = new Vector2(isSandbox ? 36f : 26f, isSandbox ? 26f : 18f);
            meadowMat.color = lushTint;
            if (meadowMat.HasProperty("_BaseMap"))
            {
                meadowMat.SetTexture("_BaseMap", BeeKingAssetRegistry.GetLushMeadowGroundTex());
                meadowMat.SetTextureScale("_BaseMap", meadowMat.mainTextureScale);
            }
            if (meadowMat.HasProperty("_BaseColor")) meadowMat.SetColor("_BaseColor", lushTint);
            if (meadowMat.HasProperty("_Smoothness")) meadowMat.SetFloat("_Smoothness", isNight ? 0.24f : 0.18f);
            floor.GetComponent<Renderer>().sharedMaterial = meadowMat;
            valleyFloorMat = meadowMat;

            var sunGo = new GameObject(isNight ? "ValleyMoonLight" : "ValleySunLight");
            sunGo.transform.SetParent(worldRoot, false);
            sunGo.transform.localRotation = Quaternion.Euler(isNight ? 44f : 48f, -34f + (builtForChapter - 1) * 14f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = sunTint;
            sun.intensity = isNight ? 0.96f : 1.62f;
            sun.shadows = LightShadows.Soft;
            valleySunLight = sun;

            if (isNight)
            {
                // Soft silver-indigo moonlit sky rim light so trees & mountain ridges read crisply at night!
                var rimGo = new GameObject("ValleyNightRimFill");
                rimGo.transform.SetParent(worldRoot, false);
                rimGo.transform.localRotation = Quaternion.Euler(36f, 145f, 0f);
                var rimL = rimGo.AddComponent<Light>();
                rimL.type = LightType.Directional;
                rimL.color = new Color(0.36f, 0.52f, 0.88f);
                rimL.intensity = 0.42f;
                rimL.shadows = LightShadows.None;
                valleyNightRimLight = rimL;
            }

            var activeIds = new HashSet<NodeId>();
            if (sim != null && sim.State != null && sim.State.nodes != null)
            {
                foreach (var rn in sim.State.nodes) activeIds.Add(rn.id);
            }
            else
            {
                foreach (var kv in BeeKingDefs.Nodes) if (!kv.Value.sandboxOnly || isSandbox) activeIds.Add(kv.Key);
            }

            var nodePositions = new List<Vector3>();
            foreach (var id in activeIds) nodePositions.Add(NodePos(id));

            // 2. Continuous Meandering 3D River & Scenic Creek Tributary (with pebbles, cattail reeds & lotus lily pads!)
            BuildValleyRiversAndStreams(isSandbox, nodePositions);

            // 3. Landmark Props near key regions (100% Upright with alignBottomToZero!)
            SpawnUprightProp(registry.motherTreePrefab, NodePos(NodeId.MotherHive) + new Vector3(-2.6f, 0f, -0.9f), 3.6f, 15f + builtForChapter * 20f);
            SpawnUprightProp(registry.gardenTrellisPrefab, NodePos(NodeId.PumpkinTrellis) + new Vector3(0.4f, 0f, 1.9f), 3.0f, 12f + builtForChapter * 18f);
            SpawnUprightProp(registry.creekPoolPrefab, NodePos(NodeId.DitchHollow) + new Vector3(-2.3f, 0.01f, -1.5f), 3.8f, 20f);
            SpawnUprightProp(registry.gardenTreePrefab, NodePos(NodeId.LycheeGarden) + new Vector3(2.5f, 0f, 1.3f), 3.8f, -35f);
            SpawnUprightProp(registry.honeycombClusterPrefab, NodePos(NodeId.SharedDepot) + new Vector3(1.5f, 0f, 0.9f), 1.6f, 0f);

            // 4. Majestic 360° Ring of 3D Mountain Peaks, Foothill Crags & Upright Pine/Hardwood Forests!
            int mtnCount = isSandbox ? 28 : 22;
            for (int i = 0; i < mtnCount; i++)
            {
                float ang = (i / (float)mtnCount) * Mathf.PI * 2f + 0.18f;
                float rx = (isSandbox ? 49f : 31.5f) + (i % 3) * 2.4f;
                float rz = (isSandbox ? 36f : 22.5f) + (i % 2) * 2.0f;
                Vector3 mPos = NudgeAwayFromNodes(new Vector3(Mathf.Cos(ang) * rx, -0.05f, Mathf.Sin(ang) * rz), nodePositions, 4.8f);
                var mtnPf = (i % 3 == 0 && registry.cliffRidgePrefab) ? registry.cliffRidgePrefab : registry.mountainPeakPrefab;
                SpawnUprightProp(mtnPf, mPos, (isSandbox ? 14.5f : 11.2f) + (i % 3) * 2.0f, ang * Mathf.Rad2Deg + 90f);

                Vector3 treePos = NudgeAwayFromNodes(new Vector3(Mathf.Cos(ang + 0.07f) * (rx - 4.8f), 0f, Mathf.Sin(ang + 0.07f) * (rz - 3.6f)), nodePositions, 3.2f);
                var treePf = (i % 3 == 0 && registry.buttressFigPrefab) ? registry.buttressFigPrefab
                           : (i % 2 == 0 ? registry.broadCanopyPrefab : registry.gardenTreePrefab);
                SpawnUprightProp(treePf, treePos, isSandbox ? 5.8f : 5.0f, i * 47f);
                SpawnUprightProp(registry.mossBoulderPrefab, treePos + new Vector3(1.6f, 0f, -1.2f), 2.1f, i * 33f);
            }

            // Scenic Inner Valley Rocky Crags / Foothills (visible right inside main overview!)
            Vector3[] innerCrags =
            {
                new Vector3(-20.5f, -0.05f, 13.5f), new Vector3(19.5f, -0.05f, 14.2f),
                new Vector3(-21.0f, -0.05f, -13.2f), new Vector3(20.0f, -0.05f, -13.8f)
            };
            for (int c = 0; c < innerCrags.Length; c++)
            {
                Vector3 cp = NudgeAwayFromNodes(innerCrags[c], nodePositions, 4.5f);
                SpawnUprightProp(c % 2 == 0 ? registry.mountainPeakPrefab : registry.cliffRidgePrefab, cp, 8.2f, c * 65f + 20f);
                if (registry.buttressFigPrefab)
                    SpawnUprightProp(registry.buttressFigPrefab, NudgeAwayFromNodes(cp + new Vector3(2.8f, 0f, -1.8f), nodePositions, 3.0f), 4.9f, c * 40f);
            }

            // 5. Dense Upright Woodland Groves, Ferns, Grass Meadows & Wildflowers across the Valley!
            var rng = new System.Random(1337 + builtForChapter * 7919 + builtForSeed);
            float scatterSpanX = isSandbox ? 45f : 28.5f;
            float scatterSpanZ = isSandbox ? 33f : 21.0f;
            int groveTargets = isSandbox ? 125 : 88;
            for (int i = 0; i < groveTargets; i++)
            {
                Vector3 p = new Vector3(
                    ((float)rng.NextDouble() * 2f - 1f) * scatterSpanX,
                    0f,
                    ((float)rng.NextDouble() * 2f - 1f) * scatterSpanZ);
                if (!IsClearOfNodes(p, nodePositions, 2.75f)) continue;

                int roll = i % 5;
                if (roll == 0 || roll == 1)
                {
                    var tPf = (i % 4 == 0 && registry.buttressFigPrefab) ? registry.buttressFigPrefab
                            : (roll == 0 ? registry.broadCanopyPrefab : registry.gardenTreePrefab);
                    SpawnUprightProp(tPf, p, 4.3f + (float)rng.NextDouble() * 1.4f, (float)rng.NextDouble() * 360f);
                    if (registry.birdNestFernPrefab)
                        SpawnUprightProp(registry.birdNestFernPrefab, p + new Vector3(1.25f, 0f, -0.9f), 1.65f, i * 61f);
                    if (registry.lushGrassPrefab)
                        SpawnUprightProp(registry.lushGrassPrefab, p + new Vector3(-1.1f, 0f, 0.85f), 1.45f, i * 23f);
                }
                else if (roll == 2)
                {
                    SpawnUprightProp(registry.mossBoulderPrefab, p, 1.85f + (float)rng.NextDouble() * 0.7f, i * 43f);
                    if (registry.lushGrassPrefab)
                        SpawnUprightProp(registry.lushGrassPrefab, p + new Vector3(-0.95f, 0f, 0.75f), 1.45f, i * 29f);
                }
                else if (roll == 3)
                {
                    var flw = (i % 3 == 0 && registry.lycheeStages != null && registry.lycheeStages.Length > 1) ? registry.lycheeStages[1]
                            : (i % 3 == 1 && registry.longanStages != null && registry.longanStages.Length > 1 ? registry.longanStages[1]
                            : (registry.wildflowerStages != null && registry.wildflowerStages.Length > 1 ? registry.wildflowerStages[1] : null));
                    SpawnUprightProp(flw, p, 1.95f, i * 53f);
                    if (registry.lushGrassPrefab)
                        SpawnUprightProp(registry.lushGrassPrefab, p + new Vector3(0.95f, 0f, 0.60f), 1.35f, i * 19f);
                }
                else
                {
                    SpawnUprightProp(registry.lushGrassPrefab ? registry.lushGrassPrefab : registry.birdNestFernPrefab, p, 1.55f, i * 37f);
                    if (registry.birdNestFernPrefab)
                        SpawnUprightProp(registry.birdNestFernPrefab, p + new Vector3(-0.85f, 0f, -0.70f), 1.50f, i * 71f);
                }
            }

            // 6. Interactive Gameplay Nodes (Player Hives, Sculpted Enemy Stronghold Cores, Flower Patches)
            foreach (var kv in BeeKingDefs.Nodes)
            {
                if (!activeIds.Contains(kv.Key)) continue;
                var def = kv.Value;
                Vector3 nPos = NodePos(def.id);
                var anchor = new GameObject($"Node_{def.id}").transform;
                anchor.SetParent(worldRoot, false);
                anchor.localPosition = nPos;
                var col = anchor.gameObject.AddComponent<SphereCollider>();
                col.radius = 1.8f;
                nodeAnchors[def.id] = anchor;
                prevFlowerStage[def.id] = -1;

                if (def.type == NodeType.PlayerHive)
                {
                    var hiveAnchor = new GameObject("PlayerMotherHive3D").transform;
                    hiveAnchor.SetParent(anchor, false);
                    if (registry.motherTreePrefab)
                        BeeKingAssetRegistry.InstantiateNormalized(registry.motherTreePrefab, hiveAnchor, Vector3.zero, 4.4f, Quaternion.Euler(0f, 22f, 0f), true);

                    // Golden sculpted Honeycomb Nest nestled visibly on the Mother Tree + warm golden sanctuary ring!
                    var nestRoot = new GameObject("GoldenBeehiveNest").transform;
                    nestRoot.SetParent(hiveAnchor, false);
                    nestRoot.localPosition = new Vector3(0.45f, 1.45f, -0.75f);
                    var honeyMat = MakeValleyLitMat(new Color(0.96f, 0.72f, 0.16f), new Color(0.32f, 0.20f, 0.03f));
                    var capMat = MakeValleyLitMat(new Color(0.58f, 0.36f, 0.10f), Color.black);
                    for (int tierIdx = 0; tierIdx < 3; tierIdx++)
                    {
                        var seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        BeeKingDefs.SafeDestroy(seg.GetComponent<Collider>());
                        seg.transform.SetParent(nestRoot, false);
                        float rad = tierIdx == 1 ? 1.15f : 0.88f;
                        seg.transform.localPosition = new Vector3(0f, -tierIdx * 0.34f, 0f);
                        seg.transform.localScale = new Vector3(rad, 0.20f, rad);
                        seg.GetComponent<Renderer>().sharedMaterial = tierIdx == 0 ? capMat : honeyMat;
                    }
                    var hole = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    BeeKingDefs.SafeDestroy(hole.GetComponent<Collider>());
                    hole.transform.SetParent(nestRoot, false);
                    hole.transform.localPosition = new Vector3(0f, -0.34f, -0.52f);
                    hole.transform.localScale = new Vector3(0.34f, 0.36f, 0.22f);
                    hole.GetComponent<Renderer>().sharedMaterial = MakeValleyLitMat(new Color(0.10f, 0.06f, 0.03f), Color.black);

                    var aura = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    aura.name = "PlayerHiveGoldenRing";
                    BeeKingDefs.SafeDestroy(aura.GetComponent<Collider>());
                    aura.transform.SetParent(hiveAnchor, false);
                    aura.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                    aura.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    aura.transform.localScale = Vector3.one * 4.4f;
                    aura.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(
                        registry.shieldRingTex ? registry.shieldRingTex : BeeKingAssetRegistry.GetSoftGlowVfxTex(),
                        new Color(1.0f, 0.86f, 0.26f, 0.90f), 3120);

                    nodeModels[def.id] = hiveAnchor.gameObject;
                }
                else if (def.type == NodeType.EmptyHollow || def.type == NodeType.AllyHive || def.type == NodeType.RivalHive || def.type == NodeType.EnemyOutpost)
                {
                    bool isEnemyBase = def.type == NodeType.EnemyOutpost || def.type == NodeType.RivalHive;
                    var p = isEnemyBase && registry.enemyStrongholdCorePrefab ? registry.enemyStrongholdCorePrefab : registry.motherTreePrefab;
                    float w = def.hasBossGuardian ? 3.15f : (isEnemyBase ? 2.65f : 2.95f);
                    var h = BeeKingAssetRegistry.InstantiateNormalized(p, anchor, Vector3.zero, w, Quaternion.Euler(0f, def.type == NodeType.AllyHive ? -40f : 35f, 0f), true);
                    if (h) nodeModels[def.id] = h.gameObject;
                }

                if (def.hasStronghold)
                {
                    var shRing = registry.CreateVfxRingObject(anchor, CombatVfxKind.StrongholdAlarm,
                        def.hasBossGuardian ? new Color(1f, 0.18f, 0.14f, 0.92f) : new Color(1f, 0.30f, 0.18f, 0.85f), true);
                    shRing.name = "StrongholdRing";
                    shRing.localPosition = new Vector3(0f, 0.14f, 0f);
                    shRing.localScale = Vector3.one * (def.hasBossGuardian ? 4.2f : 3.3f);
                    nodeStrongholdRings[def.id] = shRing.gameObject;

                    // Polluted dark-violet blight patch around active Strongholds (transforms into blooming emerald flowers once purified!)
                    var blight = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    blight.name = "BlightGroundPatch";
                    BeeKingDefs.SafeDestroy(blight.GetComponent<Collider>());
                    blight.transform.SetParent(anchor, false);
                    blight.transform.localPosition = new Vector3(0f, 0.045f, 0f);
                    blight.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    blight.transform.localScale = Vector3.one * (def.hasBossGuardian ? 8.6f : 7.0f);
                    blight.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(
                        BeeKingAssetRegistry.GetPollenDustCloudTex(), new Color(0.28f, 0.09f, 0.36f, 0.68f), 3015);
                    nodeBlightPatches[def.id] = blight;
                }

                // Settle-Capable Hollow Outer Green Ring (visible under enemy-occupied OR liberated EmptyHollows so players know at a glance it can become a Sub-Colony!)
                if (def.type == NodeType.EmptyHollow)
                {
                    var greenRing = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    greenRing.name = "HollowSettleGreenRing";
                    BeeKingDefs.SafeDestroy(greenRing.GetComponent<Collider>());
                    greenRing.transform.SetParent(anchor, false);
                    greenRing.transform.localPosition = new Vector3(0f, 0.11f, 0f);
                    greenRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    greenRing.transform.localScale = Vector3.one * 4.85f;
                    greenRing.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(
                        registry.shieldRingTex ? registry.shieldRingTex : BeeKingAssetRegistry.GetHexShieldVfxTex(),
                        new Color(0.16f, 0.96f, 0.44f, 0.94f), 3125);
                    greenRing.SetActive(false);
                    nodeHollowGreenRings[def.id] = greenRing;
                }

                // Night Chapters (C2 & C5): Warm golden hive/flower lanterns & eerie crimson-violet stronghold beacons!
                if (isNight)
                {
                    bool isEnemyNode = def.hasStronghold || def.type == NodeType.EnemyOutpost || def.type == NodeType.RivalHive;
                    var lgGo = new GameObject("NightNodeLantern");
                    lgGo.transform.SetParent(anchor, false);
                    lgGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
                    var ptL = lgGo.AddComponent<Light>();
                    ptL.type = LightType.Point;
                    ptL.color = isEnemyNode ? new Color(1.0f, 0.28f, 0.42f) : new Color(1.0f, 0.78f, 0.30f);
                    ptL.intensity = def.id == NodeId.MotherHive ? 4.2f : (isEnemyNode ? 2.8f : 3.2f);
                    ptL.range = def.id == NodeId.MotherHive ? 11.5f : 8.5f;
                    ptL.shadows = LightShadows.None;
                    nodeNightLanterns[def.id] = ptL;
                }
            }

            if (registry.silkGatePrefab)
            {
                var h = BeeKingAssetRegistry.InstantiateNormalized(registry.silkGatePrefab, worldRoot,
                    Vector3.Lerp(NodePos(NodeId.PumpkinTrellis), NodePos(NodeId.CrossroadsHollow), 0.5f), 2.0f, Quaternion.identity, true);
                if (h) silkWebOverlay = h.gameObject;
            }

            // 7. Ambient Drifting Golden Sunlit Pollen Motes (Day) OR Glowing Bioluminescent Fireflies (Night Chapters 2 & 5)!
            Color moteCol = isNight ? new Color(0.72f, 1.0f, 0.28f, 0.98f) : new Color(1f, 0.92f, 0.38f, 0.85f);
            var moteMat = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(null, moteCol, 3175);
            var fireflyHaloMat = isNight ? BeeKingAssetRegistry.CreateTransparentUnlitMaterial(BeeKingAssetRegistry.GetSoftGlowVfxTex(), new Color(0.68f, 1.0f, 0.32f, 0.58f), 3176) : null;
            int moteTotal = isNight ? 38 : 24;
            for (int m = 0; m < moteTotal; m++)
            {
                float a = (m / (float)moteTotal) * Mathf.PI * 2f;
                float r = 4.2f + (m % 6) * 3.8f;
                Vector3 basePt = new Vector3(Mathf.Cos(a) * r, 1.15f + (m % 3) * 0.45f, Mathf.Sin(a) * r * 0.75f);
                var mote = new GameObject((isNight ? "ValleyFirefly_" : "ValleyPollenMote_") + m);
                mote.transform.SetParent(worldRoot, false);
                mote.AddComponent<MeshFilter>().sharedMesh = BeeKingAssetRegistry.GetSparkDiamondMesh();
                mote.AddComponent<MeshRenderer>().sharedMaterial = moteMat;
                mote.transform.localPosition = basePt;
                mote.transform.localScale = Vector3.one * (isNight ? 0.50f : 0.42f);
                if (isNight && fireflyHaloMat != null)
                {
                    var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    halo.name = "FireflyGlow";
                    BeeKingDefs.SafeDestroy(halo.GetComponent<Collider>());
                    halo.transform.SetParent(mote.transform, false);
                    halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    halo.transform.localScale = Vector3.one * 2.15f;
                    halo.GetComponent<Renderer>().sharedMaterial = fireflyHaloMat;
                }
                ambientPollenMotes.Add(mote.transform);
                ambientMoteAnchors.Add(basePt);
            }

            // FULL-MAP SEAMLESS FOG-OF-WAR BLANKET
            fullMapFogPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fullMapFogPlane.name = "FullMapFogOfWarBlanket";
            BeeKingDefs.SafeDestroy(fullMapFogPlane.GetComponent<Collider>());
            fullMapFogPlane.transform.SetParent(worldRoot, false);
            fullMapFogPlane.transform.position = new Vector3(fogWorldCenterX, 2.05f, fogWorldCenterZ);
            fullMapFogPlane.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            fullMapFogPlane.transform.localScale = new Vector3(fogWorldSpanX, fogWorldSpanZ, 1f);
            fullMapFogPlane.GetComponent<Renderer>().sharedMaterial =
                BeeKingAssetRegistry.CreateTransparentUnlitMaterial(fogTexture, Color.white, 3190);

            questWayfinderRing = registry.CreateVfxRingObject(worldRoot, CombatVfxKind.ReinforceArrival, new Color(0.32f, 1f, 0.55f, 0.95f), true).gameObject;
            questWayfinderRing.name = "QuestWayfinderRing";

            CameraFocus = NodePos(NodeId.MotherHive);
            OrthoSize = isSandbox ? 20.5f : 15.5f;
            fogUpdateTimer = 99f;
        }

        void BuildValleyRiversAndStreams(bool isSandbox, List<Vector3> nodePositions)
        {
            float spanX = isSandbox ? 54f : 36f;
            float spanZ = isSandbox ? 38f : 26f;

            // Main Meandering Crystal River winding smoothly across the valley floor (zero sharp elbows!)
            var mainRiverPts = new List<Vector3>();
            const int segs = 64;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float x = Mathf.Lerp(-spanX, spanX, t);
                float z = Mathf.Lerp(spanZ * 0.56f, -spanZ * 0.58f, t)
                        + Mathf.Sin(t * Mathf.PI * 2.4f + builtForChapter * 0.5f) * 4.8f
                        - 4.8f * Mathf.Exp(-x * x / 42f);
                mainRiverPts.Add(NudgeAwayFromNodes(new Vector3(x, 0.035f, z), nodePositions, 2.85f));
            }
            SmoothRiverCurve(mainRiverPts, 5);
            CreateRiverRibbonMesh("MainValleyRiver", mainRiverPts, isSandbox ? 2.45f : 1.95f, nodePositions);

            // Northern Mountain Brook Tributary joining smoothly into the main river
            var creekPts = new List<Vector3>();
            for (int i = 0; i <= 28; i++)
            {
                float u = i / 28f;
                Vector3 joinPt = mainRiverPts[24];
                Vector3 startPt = new Vector3(spanX * 0.30f, 0.035f, spanZ * 0.88f);
                Vector3 p = Vector3.Lerp(startPt, joinPt, u) + new Vector3(Mathf.Sin(u * Mathf.PI * 1.8f) * 2.6f, 0f, 0f);
                creekPts.Add(NudgeAwayFromNodes(p, nodePositions, 2.65f));
            }
            SmoothRiverCurve(creekPts, 4);
            CreateRiverRibbonMesh("TributaryBrook", creekPts, 1.25f, nodePositions);
        }

        static void SmoothRiverCurve(List<Vector3> pts, int passes)
        {
            if (pts == null || pts.Count < 4) return;
            var tmp = new Vector3[pts.Count];
            for (int pass = 0; pass < passes; pass++)
            {
                tmp[0] = pts[0];
                tmp[pts.Count - 1] = pts[pts.Count - 1];
                for (int i = 1; i < pts.Count - 1; i++)
                    tmp[i] = pts[i - 1] * 0.28f + pts[i] * 0.44f + pts[i + 1] * 0.28f;
                for (int i = 1; i < pts.Count - 1; i++) pts[i] = tmp[i];
            }
        }

        void CreateRiverRibbonMesh(string name, List<Vector3> path, float halfWidth, List<Vector3> nodePositions)
        {
            if (path == null || path.Count < 2) return;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var bankVerts = new List<Vector3>();
            var bankTris = new List<int>();
            float dist = 0f;

            for (int i = 0; i < path.Count; i++)
            {
                Vector3 p = path[i];
                Vector3 fwd = i == 0 ? (path[1] - path[0]).normalized
                            : i == path.Count - 1 ? (path[i] - path[i - 1]).normalized
                            : (path[i + 1] - path[i - 1]).normalized;
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x).normalized;
                if (i > 0) dist += Vector3.Distance(path[i], path[i - 1]);

                float wMod = halfWidth * (0.88f + 0.24f * Mathf.Sin(i * 0.65f));
                verts.Add(p - right * wMod);
                verts.Add(p + right * wMod);
                uvs.Add(new Vector2(0f, dist * 0.16f));
                uvs.Add(new Vector2(1f, dist * 0.16f));

                float bankW = wMod + 0.55f;
                bankVerts.Add(new Vector3(p.x, 0.015f, p.z) - right * bankW);
                bankVerts.Add(new Vector3(p.x, 0.015f, p.z) + right * bankW);

                if (i < path.Count - 1)
                {
                    int b = i * 2;
                    tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                    tris.Add(b + 1); tris.Add(b + 2); tris.Add(b + 3);
                    bankTris.Add(b); bankTris.Add(b + 2); bankTris.Add(b + 1);
                    bankTris.Add(b + 1); bankTris.Add(b + 2); bankTris.Add(b + 3);
                }

                // Scatter riverbank reeds, mossy stones & floating water lilies along the stream!
                if (i > 1 && i < path.Count - 2 && i % 3 == 0)
                {
                    float side = (i % 6 == 0) ? 1f : -1f;
                    Vector3 bankPos = new Vector3(p.x, 0f, p.z) + right * (side * (wMod + 0.35f));
                    if (IsClearOfNodes(bankPos, nodePositions, 2.3f))
                    {
                        if (registry.riverReedsPrefab)
                            SpawnUprightProp(registry.riverReedsPrefab, bankPos, 1.35f, i * 47f);
                        if (i % 6 == 0 && registry.mossBoulderPrefab)
                            SpawnUprightProp(registry.mossBoulderPrefab, new Vector3(p.x, 0f, p.z) - right * (side * (wMod + 0.42f)), 1.20f, i * 31f);
                    }
                    if (i % 6 == 3 && registry.waterLilyPrefab && halfWidth > 1.6f)
                        SpawnUprightProp(registry.waterLilyPrefab, new Vector3(p.x, 0.04f, p.z) + right * (side * wMod * 0.42f), 0.95f, i * 67f);
                }
            }

            // Pebble/Sand Riverbed Rim underneath water
            bool nightRiver = !BeeKingDefs.IsSandboxMode(builtForMode) && BeeKingDefs.IsNightChapter(builtForChapter);
            Color bankCol = nightRiver ? new Color(0.16f, 0.20f, 0.28f) : new Color(0.32f, 0.29f, 0.22f);
            var bankGo = new GameObject(name + "_StoneBank");
            bankGo.transform.SetParent(worldRoot, false);
            var bankMesh = new Mesh { name = name + "_BankMesh" };
            bankMesh.SetVertices(bankVerts); bankMesh.SetTriangles(bankTris, 0);
            bankMesh.RecalculateNormals(); bankMesh.RecalculateBounds();
            bankGo.AddComponent<MeshFilter>().sharedMesh = bankMesh;
            var bankMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { color = bankCol };
            if (bankMat.HasProperty("_BaseColor")) bankMat.SetColor("_BaseColor", bankCol);
            if (bankMat.HasProperty("_Smoothness")) bankMat.SetFloat("_Smoothness", 0.35f);
            bankGo.AddComponent<MeshRenderer>().sharedMaterial = bankMat;

            // Shimmering Flowing Water Ribbon (Moonlit Cyan-Silver at Night!)
            var waterGo = new GameObject(name);
            waterGo.transform.SetParent(worldRoot, false);
            var waterMesh = new Mesh { name = name + "_WaterMesh" };
            waterMesh.SetVertices(verts); waterMesh.SetUVs(0, uvs); waterMesh.SetTriangles(tris, 0);
            waterMesh.RecalculateNormals(); waterMesh.RecalculateBounds();
            waterGo.AddComponent<MeshFilter>().sharedMesh = waterMesh;
            Color waterTint = nightRiver ? new Color(0.62f, 0.86f, 1.0f, 0.95f) : Color.white;
            var waterMat = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(BeeKingAssetRegistry.GetRiverRippleTex(), waterTint, 3020);
            waterGo.AddComponent<MeshRenderer>().sharedMaterial = waterMat;
            riverFlowMats.Add(waterMat);
        }

        static Vector3 NudgeAwayFromNodes(Vector3 pt, List<Vector3> nodes, float minRadius)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                Vector3 n = nodes[i];
                Vector2 diff = new Vector2(pt.x - n.x, pt.z - n.z);
                float d = diff.magnitude;
                if (d < minRadius)
                {
                    Vector2 dir = d > 0.01f ? diff / d : Vector2.down;
                    pt.x = n.x + dir.x * minRadius;
                    pt.z = n.z + dir.y * minRadius;
                }
            }
            return pt;
        }

        static bool IsClearOfNodes(Vector3 pt, List<Vector3> nodes, float minRadius)
        {
            float r2 = minRadius * minRadius;
            for (int i = 0; i < nodes.Count; i++)
            {
                float dx = pt.x - nodes[i].x, dz = pt.z - nodes[i].z;
                if (dx * dx + dz * dz < r2) return false;
            }
            return true;
        }

        void SpawnUprightProp(GameObject prefab, Vector3 pos, float width, float yaw)
        {
            if (!prefab) return;
            BeeKingAssetRegistry.InstantiateNormalized(prefab, worldRoot, pos, width, Quaternion.Euler(0f, yaw, 0f), true);
        }

        void UpdateFullMapFogTexture(BeeKingSimulation sim)
        {
            EnsureFogBuffers();
            var clearCircles = new List<Vector3>(24);

            bool isSandbox = BeeKingDefs.IsSandboxMode(sim.State.mode);
            foreach (var c in sim.State.colonies)
            {
                if (c == null || !c.isOwned) continue;
                Vector3 p = NodePos(c.colonyId);
                clearCircles.Add(new Vector3(p.x, p.z, isSandbox ? 11.2f : 8.6f));
            }
            foreach (var n in sim.State.nodes)
            {
                if (!n.discovered) continue;
                Vector3 p = NodePos(n.id);
                clearCircles.Add(new Vector3(p.x, p.z, isSandbox ? 11.0f : 8.2f));
            }
            foreach (var sq in sim.State.squads)
            {
                Vector3 p = ComputeSquadWorldPos(sq);
                clearCircles.Add(new Vector3(p.x, p.z, sq.scouts > 0 ? (isSandbox ? 9.5f : 7.2f) : (isSandbox ? 6.8f : 5.2f)));
            }

            float minX = fogWorldCenterX - fogWorldSpanX * 0.5f;
            float minZ = fogWorldCenterZ - fogWorldSpanZ * 0.5f;
            const float Feather = 3.6f;

            for (int y = 0; y < FogTexH; y++)
            {
                float wz = minZ + ((y + 0.5f) / FogTexH) * fogWorldSpanZ;
                int rowOff = y * FogTexW;
                for (int x = 0; x < FogTexW; x++)
                {
                    float wx = minX + ((x + 0.5f) / FogTexW) * fogWorldSpanX;
                    int idx = rowOff + x;

                    float bestClear = clearedMask[idx];
                    for (int k = 0; k < clearCircles.Count; k++)
                    {
                        var vc = clearCircles[k];
                        float dx = wx - vc.x;
                        float dz = wz - vc.y;
                        float rOut = vc.z + Feather;
                        float d2 = dx * dx + dz * dz;
                        if (d2 >= rOut * rOut) continue;
                        float d = Mathf.Sqrt(d2);
                        float vis = d <= vc.z ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (d - vc.z) / Feather);
                        if (vis > bestClear) bestClear = vis;
                    }
                    clearedMask[idx] = bestClear;

                    float m = mistNoise[idx];
                    float finalAlpha = Mathf.Lerp(0.91f + m * 0.07f, 0f, bestClear);

                    bool nightFog = !isSandbox && BeeKingDefs.IsNightChapter(builtForChapter);
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(((nightFog ? 0.03f : 0.08f) + m * (nightFog ? 0.045f : 0.08f)) * 255f), 0, 255);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(((nightFog ? 0.05f : 0.12f) + m * (nightFog ? 0.065f : 0.09f)) * 255f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(((nightFog ? 0.13f : 0.16f) + m * (nightFog ? 0.11f : 0.10f)) * 255f), 0, 255);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(finalAlpha * 255f), 0, 255);
                    fogPixels[idx] = new Color32(r, g, b, a);
                }
            }

            fogTexture.SetPixels32(fogPixels);
            fogTexture.Apply(false, false);
        }

        public void SelectNode(NodeId id) => SelectedNode = id;
        public void SetQuestTargetNode(NodeId id) => questTargetNode = id;

        public void TriggerPurificationBloom(NodeId id)
        {
            pendingWaveNodes.Add(id);
            nodeBloomAnimAge[id] = 0f;
        }

        public void StartAncientTreeBloomFinale(BeeKingSimulation sim)
        {
            StopAncientTreeBloomFinale();
            if (!worldRoot || registry == null) return;
            if (sim != null)
            {
                int ch = Mathf.Clamp(sim.State.chapter, 1, 6);
                int seed = sim.State.mapLayoutSeed;
                GameMode mode = sim.State.mode;
                if (builtForChapter != ch || builtForSeed != seed || builtForMode != mode)
                    BuildValleyEnvironment(ch, seed, mode, sim);

                foreach (var n in sim.State.nodes)
                {
                    n.discovered = true;
                    n.strongholdActive = false;
                    if (sim.State.purifiedNodes != null && !sim.State.purifiedNodes.Contains(n.id))
                        sim.State.purifiedNodes.Add(n.id);
                    TriggerPurificationBloom(n.id);
                }
                if (clearedMask != null)
                {
                    for (int i = 0; i < clearedMask.Length; i++) clearedMask[i] = 1f;
                    UpdateFullMapFogTexture(sim);
                }
            }

            finaleStartPos = NodePos(NodeId.MotherHive);
            finaleTreePos = NodePos(NodeId.LycheeGarden);
            IsAncientTreeFinaleActive = true;
            finaleElapsed = 0f;

            finaleRoot = new GameObject("AncientTreeBloomFinale");
            finaleRoot.transform.SetParent(worldRoot, false);
            finaleRoot.transform.localPosition = finaleTreePos;

            // Majestic Ancient Tree centerpiece crowned in golden sunlight + radiant golden aura halo
            if (registry.motherTreePrefab)
                BeeKingAssetRegistry.InstantiateNormalized(registry.motherTreePrefab, finaleRoot.transform, Vector3.zero, 7.2f, Quaternion.Euler(0f, 18f, 0f), true);

            var auraDisc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            auraDisc.name = "AncientTreeGoldenAura";
            BeeKingDefs.SafeDestroy(auraDisc.GetComponent<Collider>());
            auraDisc.transform.SetParent(finaleRoot.transform, false);
            auraDisc.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            auraDisc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            auraDisc.transform.localScale = Vector3.one * 11.5f;
            auraDisc.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(
                BeeKingAssetRegistry.GetSoftGlowVfxTex(), new Color(1.0f, 0.90f, 0.34f, 0.72f), 3195);

            var lightGo = new GameObject("AncientTreeRadiantLight");
            lightGo.transform.SetParent(finaleRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.8f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.88f, 0.36f);
            pt.intensity = 6.5f;
            pt.range = 24f;
            pt.shadows = LightShadows.None;

            // Glowing Pure Nectar Orb soaring from MotherHive -> Heart of Ancient Tree (0..1.65s)
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "PureNectarOrb";
            BeeKingDefs.SafeDestroy(orb.GetComponent<Collider>());
            orb.transform.SetParent(worldRoot, false);
            orb.transform.localPosition = finaleStartPos + Vector3.up * 2.2f;
            orb.transform.localScale = Vector3.one * 1.15f;
            orb.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(
                BeeKingAssetRegistry.GetSoftGlowVfxTex(), new Color(1.0f, 0.90f, 0.30f, 0.98f), 3220);
            finaleNectarOrb = orb.transform;

            // Ring of 16 radiant 3D blooming flowers around the Ancient Tree (springs open on Nectar impact!)
            var fRing = new GameObject("AncientTreeFlowerCrown").transform;
            fRing.SetParent(finaleRoot.transform, false);
            fRing.localScale = Vector3.one * 0.01f;
            GameObject[] fPool =
            {
                registry.wildflowerStages != null && registry.wildflowerStages.Length > 1 ? registry.wildflowerStages[1] : null,
                registry.longanStages != null && registry.longanStages.Length > 1 ? registry.longanStages[1] : null,
                registry.lycheeStages != null && registry.lycheeStages.Length > 1 ? registry.lycheeStages[1] : null
            };
            for (int k = 0; k < 16; k++)
            {
                float a = (k / 16f) * Mathf.PI * 2f;
                float r = (k % 2 == 0) ? 3.2f : 4.8f;
                var pf = fPool[k % fPool.Length] ?? registry.lushGrassPrefab;
                if (pf)
                    BeeKingAssetRegistry.InstantiateNormalized(pf, fRing, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), (k % 2 == 0) ? 2.15f : 1.75f, Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f), true);
            }
            finaleFlowerRing = fRing;

            // 3 Concentric Golden-Emerald Forest Revival Wave Rings
            Color[] waveCols =
            {
                new Color(1.00f, 0.92f, 0.38f, 0.96f),
                new Color(0.55f, 1.00f, 0.46f, 0.90f),
                new Color(1.00f, 0.78f, 0.86f, 0.85f)
            };
            for (int w = 0; w < 3; w++)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
                ring.name = $"AncientRevivalWave_{w}";
                BeeKingDefs.SafeDestroy(ring.GetComponent<Collider>());
                ring.transform.SetParent(finaleRoot.transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.25f + w * 0.08f, 0f);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ring.transform.localScale = Vector3.one * 0.1f;
                ring.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(
                    registry.shieldRingTex ? registry.shieldRingTex : BeeKingAssetRegistry.GetSoftGlowVfxTex(), waveCols[w], 3205 + w);
                ring.SetActive(false);
                finaleWaveRings.Add(ring.transform);
            }

            // 32 Rising Golden Pollen & Petal Motes showering the revived forest
            var petalMat = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(null, new Color(1.0f, 0.92f, 0.44f, 0.95f), 3215);
            for (int m = 0; m < 32; m++)
            {
                float a = (m / 32f) * Mathf.PI * 2f;
                float r = 1.6f + (m % 5) * 2.1f;
                Vector3 bp = new Vector3(Mathf.Cos(a) * r, 0.8f + (m % 4) * 0.9f, Mathf.Sin(a) * r);
                var ptObj = new GameObject($"FinalePetal_{m}");
                ptObj.transform.SetParent(finaleRoot.transform, false);
                ptObj.AddComponent<MeshFilter>().sharedMesh = BeeKingAssetRegistry.GetSparkDiamondMesh();
                ptObj.AddComponent<MeshRenderer>().sharedMaterial = petalMat;
                ptObj.transform.localPosition = bp;
                ptObj.transform.localScale = Vector3.one * 0.65f;
                ptObj.SetActive(false);
                finalePetals.Add(ptObj.transform);
                finalePetalBase.Add(bp);
            }

            CameraFocus = Vector3.Lerp(finaleStartPos, finaleTreePos, 0.65f);
            OrthoSize = 15.5f;
        }

        public void StopAncientTreeBloomFinale()
        {
            IsAncientTreeFinaleActive = false;
            if (finaleNectarOrb) BeeKingDefs.SafeDestroy(finaleNectarOrb.gameObject);
            if (finaleRoot) BeeKingDefs.SafeDestroy(finaleRoot);
            finaleNectarOrb = null;
            finaleRoot = null;
            finaleFlowerRing = null;
            finaleWaveRings.Clear();
            finalePetals.Clear();
            finalePetalBase.Clear();
        }

        void UpdateAncientTreeFinale(float dt)
        {
            if (!IsAncientTreeFinaleActive || !finaleRoot) return;
            finaleElapsed += dt;
            const float ImpactTime = 1.60f;

            // Smooth camera pan directly onto the blooming Ancient Tree
            CameraFocus = Vector3.Lerp(CameraFocus, finaleTreePos, Mathf.Min(1f, dt * 3.2f));
            OrthoSize = Mathf.Lerp(OrthoSize, finaleElapsed < ImpactTime ? 13.5f : 15.2f, Mathf.Min(1f, dt * 1.8f));

            // Phase 1: Pure Nectar Orb flies in high golden arc into the Ancient Tree heart
            if (finaleNectarOrb)
            {
                if (finaleElapsed < ImpactTime)
                {
                    float u = Mathf.SmoothStep(0f, 1f, finaleElapsed / ImpactTime);
                    Vector3 pos = Vector3.Lerp(finaleStartPos, finaleTreePos, u);
                    pos.y = 2.0f + Mathf.Sin(u * Mathf.PI) * 6.5f;
                    finaleNectarOrb.localPosition = pos;
                    finaleNectarOrb.localScale = Vector3.one * (1.1f + 0.35f * Mathf.Sin(finaleElapsed * 10f));
                }
                else
                {
                    finaleNectarOrb.gameObject.SetActive(false);
                }
            }

            // Phase 2: Impact! Ancient Tree blossoms, 3 concentric golden-emerald waves sweep the forest & Dawn Sunrise illuminates the entire valley!
            if (finaleElapsed >= ImpactTime)
            {
                float post = finaleElapsed - ImpactTime;
                CurrentSunrise01 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(post / 2.8f));
                ApplyDawnSunriseLighting(CurrentSunrise01);
                if (finaleFlowerRing)
                {
                    float g = Mathf.Clamp01(post / 0.95f);
                    float pop = g < 1f ? Mathf.Sin(g * Mathf.PI * 0.68f) / Mathf.Sin(Mathf.PI * 0.68f) * 1.12f : 1.0f;
                    finaleFlowerRing.localScale = Vector3.one * Mathf.Clamp(pop, 0.05f, 1.18f);
                }
                for (int w = 0; w < finaleWaveRings.Count; w++)
                {
                    float wAge = post - w * 0.38f;
                    bool showW = wAge > 0f && wAge < 2.6f;
                    finaleWaveRings[w].gameObject.SetActive(showW);
                    if (showW)
                    {
                        float wn = Mathf.Clamp01(wAge / 2.6f);
                        finaleWaveRings[w].localScale = Vector3.one * Mathf.Lerp(1.5f, 44f, Mathf.SmoothStep(0f, 1f, wn));
                        var rMat = finaleWaveRings[w].GetComponent<Renderer>()?.sharedMaterial;
                        if (rMat != null)
                        {
                            Color c = w == 0 ? new Color(1.0f, 0.92f, 0.38f, 1f - wn) : w == 1 ? new Color(0.50f, 1.0f, 0.45f, (1f - wn) * 0.9f) : new Color(1.0f, 0.78f, 0.86f, (1f - wn) * 0.85f);
                            if (rMat.HasProperty("_BaseColor")) rMat.SetColor("_BaseColor", c);
                            if (rMat.HasProperty("_Color")) rMat.SetColor("_Color", c);
                        }
                    }
                }
                for (int m = 0; m < finalePetals.Count; m++)
                {
                    finalePetals[m].gameObject.SetActive(true);
                    Vector3 bp = finalePetalBase[m];
                    finalePetals[m].localPosition = bp + new Vector3(Mathf.Sin(post * 1.8f + m) * 1.4f, post * (1.2f + (m % 3) * 0.45f), Mathf.Cos(post * 1.6f + m) * 1.4f);
                    finalePetals[m].localRotation = Quaternion.Euler(post * 80f + m * 20f, post * 120f, 0f);
                }
            }
        }

        void EnsurePurifiedBloomGarden(NodeId id, Transform anchor)
        {
            if (nodeBloomGardens.ContainsKey(id) && nodeBloomGardens[id]) return;
            var root = new GameObject("PurifiedBloomGarden");
            root.transform.SetParent(anchor, false);
            root.transform.localPosition = Vector3.zero;

            // Sunlit emerald-gold purified meadow patch replacing polluted blight soil
            var meadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            meadow.name = "PurifiedMeadowPatch";
            BeeKingDefs.SafeDestroy(meadow.GetComponent<Collider>());
            meadow.transform.SetParent(root.transform, false);
            meadow.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            meadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            meadow.transform.localScale = Vector3.one * 8.2f;
            meadow.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(
                BeeKingAssetRegistry.GetPollenDustCloudTex(), new Color(0.42f, 0.92f, 0.38f, 0.62f), 3018);

            // Ring of blooming 3D wildflowers & lush green grass tufts springing up around the cleansed stronghold!
            GameObject[] flowerChoices =
            {
                registry.wildflowerStages != null && registry.wildflowerStages.Length > 1 ? registry.wildflowerStages[1] : null,
                registry.longanStages != null && registry.longanStages.Length > 1 ? registry.longanStages[1] : null,
                registry.lycheeStages != null && registry.lycheeStages.Length > 1 ? registry.lycheeStages[1] : null
            };
            int count = 8;
            for (int k = 0; k < count; k++)
            {
                float ang = (k / (float)count) * Mathf.PI * 2f + 0.25f;
                float rad = (k % 2 == 0) ? 2.55f : 3.45f;
                Vector3 pos = new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                GameObject pf = (k % 3 == 2 && registry.lushGrassPrefab) ? registry.lushGrassPrefab : flowerChoices[k % flowerChoices.Length];
                if (!pf) pf = registry.lushGrassPrefab;
                if (pf)
                    BeeKingAssetRegistry.InstantiateNormalized(pf, root.transform, pos, (k % 2 == 0) ? 1.55f : 1.30f, Quaternion.Euler(0f, ang * Mathf.Rad2Deg, 0f), true);
            }

            // Expanding golden-emerald Purification Wave Ring (animates outward on first view!)
            var wave = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wave.name = "PurificationWaveRing";
            BeeKingDefs.SafeDestroy(wave.GetComponent<Collider>());
            wave.transform.SetParent(anchor, false);
            wave.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            wave.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            wave.transform.localScale = Vector3.one * 0.5f;
            wave.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(
                registry.shieldRingTex ? registry.shieldRingTex : BeeKingAssetRegistry.GetSoftGlowVfxTex(),
                new Color(0.68f, 1.0f, 0.44f, 0.92f), 3190);
            nodeBloomWaveRings[id] = wave;

            nodeBloomGardens[id] = root;
            if (!nodeBloomAnimAge.ContainsKey(id))
                nodeBloomAnimAge[id] = pendingWaveNodes.Contains(id) ? 0f : 3.0f;
            pendingWaveNodes.Remove(id);
        }
        public void FocusOverview()
        {
            bool isSandbox = BeeKingDefs.IsSandboxMode(builtForMode);
            CameraFocus = Vector3.zero;
            OrthoSize = isSandbox ? 28.5f : 20.0f;
        }

        public void SnapHome(NodeId colonyId) => CameraFocus = NodePos(colonyId);

        public void FocusNode(NodeId id)
        {
            SelectedNode = id;
            CameraFocus = NodePos(id);
        }

        public void PanByScreenDelta(Vector2 deltaPixels)
        {
            bool isSandbox = BeeKingDefs.IsSandboxMode(builtForMode);
            float maxX = isSandbox ? 44f : 28f;
            float maxZ = isSandbox ? 32f : 21f;
            float worldPerPixel = (OrthoSize * 2f) / Mathf.Max(200f, Screen.height);
            CameraFocus += new Vector3(-deltaPixels.x, 0f, -deltaPixels.y) * worldPerPixel;
            CameraFocus = new Vector3(Mathf.Clamp(CameraFocus.x, -maxX, maxX), 0f, Mathf.Clamp(CameraFocus.z, -maxZ, maxZ));
        }

        public void ZoomByDelta(float delta)
        {
            float maxOrtho = BeeKingDefs.IsSandboxMode(builtForMode) ? 36f : 24f;
            OrthoSize = Mathf.Clamp(OrthoSize - delta, 6.5f, maxOrtho);
        }

        public void SyncView(BeeKingSimulation sim, bool isActiveView, bool highContrastTrails, bool isMacroShowcase)
        {
            worldRoot.gameObject.SetActive(isActiveView);
            if (!isActiveView || sim == null) return;
            if (isMacroShowcase) { RunMacroShowcaseFrame(); return; }

            int ch = Mathf.Clamp(sim.State.chapter, 1, 6);
            int seed = sim.State.mapLayoutSeed;
            GameMode mode = sim.State.mode;
            if (builtForChapter != ch || builtForSeed != seed || builtForMode != mode)
                BuildValleyEnvironment(ch, seed, mode, sim);

            bool isNightSync = !BeeKingDefs.IsSandboxMode(mode) && BeeKingDefs.IsNightChapter(builtForChapter);
            float dawn01 = IsAncientTreeFinaleActive ? CurrentSunrise01 : (builtForChapter == 6 && sim.State.c6Completed ? 1f : 0f);
            if (isNightSync && dawn01 > 0.001f)
                ApplyDawnSunriseLighting(dawn01);
            else if (valleyCamera)
                valleyCamera.backgroundColor = isNightSync ? new Color(0.035f, 0.055f, 0.125f) : new Color(0.12f, 0.22f, 0.16f);

            float animT = BeeKingDefs.VisualTime;
            if (IsAncientTreeFinaleActive) UpdateAncientTreeFinale(BeeKingDefs.VisualDeltaTime);
            foreach (var rm in riverFlowMats)
            {
                if (!rm) continue;
                Vector2 off = new Vector2(0f, -animT * 0.22f);
                rm.mainTextureOffset = off;
                if (rm.HasProperty("_BaseMap")) rm.SetTextureOffset("_BaseMap", off);
            }
            for (int m = 0; m < ambientPollenMotes.Count; m++)
            {
                var tr = ambientPollenMotes[m];
                if (!tr) continue;
                Vector3 bp = ambientMoteAnchors[m];
                tr.localPosition = bp + new Vector3(Mathf.Sin(animT * 0.9f + m) * 0.55f, Mathf.Cos(animT * 1.3f + m * 0.7f) * 0.25f, Mathf.Cos(animT * 0.8f + m) * 0.55f);
                tr.localRotation = Quaternion.Euler(0f, animT * 45f + m * 30f, 0f);
                if (isNightSync)
                    tr.localScale = Vector3.one * (0.44f + 0.14f * Mathf.Sin(animT * 3.2f + m * 1.3f));
            }

            foreach (var lr in routeLines)
            {
                if (!lr) continue;
                lr.startWidth = highContrastTrails ? 0.24f : 0.14f;
                lr.endWidth = lr.startWidth;
            }

            fogUpdateTimer += Application.isPlaying ? Time.deltaTime : 1f;
            if (fogUpdateTimer >= 0.08f)
            {
                fogUpdateTimer = 0f;
                UpdateFullMapFogTexture(sim);
            }

            foreach (var n in sim.State.nodes)
            {
                var def = BeeKingDefs.Nodes[n.id];
                if (nodeAnchors.TryGetValue(n.id, out var anchor))
                {
                    anchor.gameObject.SetActive(true);
                    if (n.isOwned && n.id != NodeId.MotherHive && anchor.Find("SubColonyHiveBadge") == null)
                    {
                        var nest = new GameObject("SubColonyHiveBadge").transform;
                        nest.SetParent(anchor, false);
                        var honeyMat = MakeValleyLitMat(new Color(0.96f, 0.72f, 0.16f), new Color(0.28f, 0.18f, 0.03f));
                        var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        BeeKingDefs.SafeDestroy(dome.GetComponent<Collider>());
                        dome.transform.SetParent(nest, false);
                        dome.transform.localPosition = new Vector3(0.35f, 1.2f, -0.55f);
                        dome.transform.localScale = new Vector3(0.95f, 1.15f, 0.95f);
                        dome.GetComponent<Renderer>().sharedMaterial = honeyMat;
                        var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        BeeKingDefs.SafeDestroy(ring.GetComponent<Collider>());
                        ring.transform.SetParent(nest, false);
                        ring.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                        ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        ring.transform.localScale = Vector3.one * 3.6f;
                        ring.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(
                            registry.shieldRingTex ? registry.shieldRingTex : BeeKingAssetRegistry.GetSoftGlowVfxTex(),
                            new Color(0.32f, 0.98f, 0.56f, 0.85f), 3120);
                    }
                }
                if (nodeModels.TryGetValue(n.id, out var mdl) && mdl)
                    mdl.SetActive(n.discovered || n.isOwned);
                if (nodeNightLanterns.TryGetValue(n.id, out var nl) && nl)
                    nl.enabled = n.discovered || n.isOwned;
                if (nodeStrongholdRings.TryGetValue(n.id, out var sr))
                {
                    sr.SetActive(n.strongholdActive && n.discovered);
                    if (sr.activeSelf)
                        BeeKingAssetRegistry.SyncMultiLayerVfx(sr.transform, CombatVfxKind.AcidMortarTelegraph,
                            def.hasBossGuardian ? new Color(1f, 0.18f, 0.14f) : new Color(1f, 0.30f, 0.18f),
                            Mathf.Repeat(animT * 0.35f, 1f), def.hasBossGuardian ? 4.2f : 3.3f, true);
                }
                if (nodeBlightPatches.TryGetValue(n.id, out var bp) && bp)
                    bp.SetActive(n.strongholdActive && n.discovered);
                if (nodeHollowGreenRings.TryGetValue(n.id, out var gr) && gr)
                {
                    bool showGreenRing = def.type == NodeType.EmptyHollow && n.discovered && !n.isOwned;
                    gr.SetActive(showGreenRing);
                    if (showGreenRing)
                    {
                        float pulse = 1.0f + 0.06f * Mathf.Sin(animT * 3.4f);
                        gr.transform.localScale = Vector3.one * ((n.strongholdActive ? 4.90f : 4.20f) * pulse);
                    }
                }

                bool isPurified = !n.strongholdActive && sim.State.purifiedNodes != null && sim.State.purifiedNodes.Contains(n.id);
                if (isPurified && nodeAnchors.TryGetValue(n.id, out var pAnchor))
                {
                    EnsurePurifiedBloomGarden(n.id, pAnchor);
                    if (nodeNightLanterns.TryGetValue(n.id, out var pnl) && pnl)
                        pnl.color = new Color(0.62f, 1.0f, 0.46f);
                    float dt = BeeKingDefs.VisualDeltaTime;
                    float age = nodeBloomAnimAge.TryGetValue(n.id, out var prevAge) ? prevAge + dt : 3f;
                    nodeBloomAnimAge[n.id] = age;
                    if (nodeBloomGardens.TryGetValue(n.id, out var garden) && garden)
                    {
                        float tGrow = Mathf.Clamp01(age / 1.15f);
                        float bounce = tGrow < 1f ? (Mathf.Sin(tGrow * Mathf.PI * 0.72f) / Mathf.Sin(Mathf.PI * 0.72f)) * 1.06f : 1f;
                        garden.transform.localScale = Vector3.one * Mathf.Clamp(bounce, 0.05f, 1.12f);
                    }
                    if (nodeBloomWaveRings.TryGetValue(n.id, out var wRing) && wRing)
                    {
                        float wNorm = age / 2.2f;
                        bool activeWave = wNorm < 1f;
                        wRing.SetActive(activeWave);
                        if (activeWave)
                        {
                            float wScale = Mathf.Lerp(1.2f, 11.5f, Mathf.SmoothStep(0f, 1f, wNorm));
                            wRing.transform.localScale = Vector3.one * wScale;
                            var rMat = wRing.GetComponent<Renderer>()?.sharedMaterial;
                            if (rMat != null)
                            {
                                Color wc = Color.Lerp(new Color(1.0f, 0.92f, 0.40f, 0.92f), new Color(0.45f, 0.98f, 0.48f, 0f), wNorm);
                                if (rMat.HasProperty("_BaseColor")) rMat.SetColor("_BaseColor", wc);
                                if (rMat.HasProperty("_Color")) rMat.SetColor("_Color", wc);
                            }
                        }
                    }
                }

                if (def.type == NodeType.FlowerPatch && n.discovered)
                {
                    int stage = !n.isBlooming ? 2 : (n.currentNectar + n.currentPollen) < (def.maxNectar + def.maxPollen) * 0.25f ? 0 : 1;
                    if (prevFlowerStage[n.id] != stage)
                    {
                        prevFlowerStage[n.id] = stage;
                        if (nodeModels.TryGetValue(n.id, out var oldM) && oldM) BeeKingDefs.SafeDestroy(oldM);
                        var prefab = registry.GetFlowerPrefab(n.id, stage);
                        if (prefab && nodeAnchors.TryGetValue(n.id, out var fAnchor))
                        {
                            var h = BeeKingAssetRegistry.InstantiateNormalized(prefab, fAnchor, Vector3.zero, 2.75f, Quaternion.identity, true);
                            if (h) nodeModels[n.id] = h.gameObject;
                        }
                    }
                }

                bool hasMb = n.miniBossPresent && n.discovered;
                if (hasMb && !nodeMiniBossModels.ContainsKey(n.id) && nodeAnchors.TryGetValue(n.id, out var mbAnchor))
                {
                    bool flyingMb = n.miniBossType == ThreatType.DragonflyMiniBoss || n.miniBossType == ThreatType.HornetBoss;
                    var mb = BeeKingAssetRegistry.InstantiateNormalized(registry.GetThreatPrefab(n.miniBossType), mbAnchor, new Vector3(1.1f, flyingMb ? 0.65f : 0.04f, -0.8f), 2.0f, Quaternion.Euler(0f, -120f, 0f), !flyingMb);
                    if (mb) nodeMiniBossModels[n.id] = mb.gameObject;
                }
                else if (!hasMb && nodeMiniBossModels.TryGetValue(n.id, out var oldMb))
                {
                    BeeKingDefs.SafeDestroy(oldMb);
                    nodeMiniBossModels.Remove(n.id);
                }
            }

            var crossNode = sim.GetNode(NodeId.CrossroadsHollow);
            if (silkWebOverlay) silkWebOverlay.SetActive(crossNode != null && crossNode.discovered && crossNode.silkActive);

            var seenSquads = new HashSet<string>();
            foreach (var sq in sim.State.squads)
            {
                seenSquads.Add(sq.squadId);
                bool isCombatSq = sq.TotalCombatCount > 0 && sq.workers == 0;
                bool isScoutSq = sq.task == SquadTask.Scout;
                bool returning = sq.state == SquadState.ReturningHome;
                Color flightCol = returning ? new Color(0.32f, 1f, 0.56f, 0.95f)
                                : isCombatSq ? new Color(1f, 0.34f, 0.16f, 0.96f)
                                : isScoutSq ? new Color(0.28f, 0.92f, 1f, 0.96f)
                                : new Color(1f, 0.84f, 0.24f, 0.94f);

                if (!squadVisuals.TryGetValue(sq.squadId, out var vis) || !vis)
                {
                    var role = sq.armorTanks > 0 ? BeeRole.ArmorTank
                             : sq.windAssassins > 0 ? BeeRole.WindAssassin
                             : sq.pollenMages > 0 ? BeeRole.PollenMage
                             : sq.venomSpitters > 0 && sq.guards == 0 ? BeeRole.VenomSpitter
                             : sq.scouts > 0 && sq.workers == 0 ? BeeRole.Scout
                             : (sq.guards > 0 && sq.workers == 0 ? BeeRole.Guard : BeeRole.Worker);
                    vis = registry.InstantiateCombatBee(role, worldRoot, Vector3.zero, isCombatSq ? 1.28f : 1.15f, Quaternion.identity);
                    squadVisuals[sq.squadId] = vis;
                }

                Vector3 curPos = ComputeSquadWorldPos(sq) + Vector3.up * (0.95f + 0.10f * Mathf.Sin(animT * 4.5f));
                Vector3 dir = ComputeSquadDirection(sq);
                if (vis)
                {
                    vis.position = curPos;
                    if (dir.sqrMagnitude > 0.001f) vis.rotation = Quaternion.LookRotation(dir, Vector3.up);
                }

                bool showFlightGuide = sq.state == SquadState.MovingToTarget || sq.state == SquadState.ReturningHome;
                if (showFlightGuide && sq.routePath != null && sq.routePath.Count >= 2)
                {
                    if (!squadFlightLines.TryGetValue(sq.squadId, out var flr) || !flr)
                    {
                        var lgo = new GameObject("SquadFlightLine_" + sq.squadId);
                        lgo.transform.SetParent(worldRoot, false);
                        flr = lgo.AddComponent<LineRenderer>();
                        flr.useWorldSpace = true;
                        flr.startWidth = 0.28f; flr.endWidth = 0.20f;
                        flr.material = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(registry.routeDotTex, Color.white, 3215);
                        squadFlightLines[sq.squadId] = flr;
                    }
                    flr.gameObject.SetActive(true);
                    flr.startColor = flightCol;
                    flr.endColor = new Color(flightCol.r, flightCol.g, flightCol.b, 0.55f);

                    int nextIdx = Mathf.Clamp(sq.routeIndex + 1, 0, sq.routePath.Count - 1);
                    int pts = 1 + (sq.routePath.Count - nextIdx);
                    flr.positionCount = pts;
                    flr.SetPosition(0, new Vector3(curPos.x, 0.55f, curPos.z));
                    for (int k = nextIdx; k < sq.routePath.Count; k++)
                    {
                        Vector3 wp = NodePos(sq.routePath[k]);
                        flr.SetPosition(1 + (k - nextIdx), new Vector3(wp.x, 0.55f, wp.z));
                    }
                }
                else
                {
                    if (squadFlightLines.TryGetValue(sq.squadId, out var flr) && flr) flr.gameObject.SetActive(false);
                }
            }
            foreach (var k in new List<string>(squadVisuals.Keys))
            {
                if (!seenSquads.Contains(k))
                {
                    if (squadVisuals[k]) BeeKingDefs.SafeDestroy(squadVisuals[k].gameObject);
                    squadVisuals.Remove(k);
                    if (squadFlightLines.TryGetValue(k, out var fl) && fl) BeeKingDefs.SafeDestroy(fl.gameObject);
                    squadFlightLines.Remove(k);
                }
            }

            var seenThreats = new HashSet<string>();
            VisibleActiveRaids.Clear();
            bool bossTelegraph = false;
            foreach (var th in sim.State.threats)
            {
                if (!th.isActive) continue;
                var nData = sim.GetNode(th.node);
                if (!th.isProactiveRaid && nData != null && !nData.discovered) continue;

                seenThreats.Add(th.threatId);
                if (th.bossTelegraphActive) bossTelegraph = true;
                if (!threatVisuals.TryGetValue(th.threatId, out var vis) || !vis)
                {
                    bool flyingTh = th.type == ThreatType.HornetHunter || th.type == ThreatType.HornetBoss || th.type == ThreatType.DragonflyMiniBoss || th.type == ThreatType.RivalColony;
                    float w = th.type == ThreatType.HornetBoss ? 1.85f : (th.isProactiveRaid ? 1.65f : 1.28f);
                    vis = BeeKingAssetRegistry.InstantiateNormalized(registry.GetThreatPrefab(th.type), worldRoot, Vector3.zero, w, Quaternion.identity, !flyingTh);
                    var motion = vis ? vis.GetComponentInChildren<FlowerKingdom.InsectMotion>() : null;
                    if (motion) motion.demoCycle = true;
                    threatVisuals[th.threatId] = vis;
                }
                if (vis)
                {
                    if (th.isProactiveRaid)
                    {
                        Vector3 a = NodePos(th.originStronghold);
                        Vector3 b = NodePos(th.targetColony);
                        float prog = Mathf.Clamp01(th.pathProgress);
                        Vector3 curRaidPos = Vector3.Lerp(a, b, prog);
                        vis.position = curRaidPos + Vector3.up * 0.35f;
                        vis.LookAt(b + Vector3.up * 0.35f);

                        // Crisp crimson marching route line showing FULL path from Origin -> Live Position -> Target Hive!
                        if (!threatRaidLines.TryGetValue(th.threatId, out var rlr) || !rlr)
                        {
                            var lgo = new GameObject("RaidMarchLine_" + th.threatId);
                            lgo.transform.SetParent(worldRoot, false);
                            rlr = lgo.AddComponent<LineRenderer>();
                            rlr.useWorldSpace = true;
                            rlr.startWidth = 0.34f; rlr.endWidth = 0.26f;
                            rlr.textureMode = LineTextureMode.Tile;
                            rlr.material = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(registry.routeDotTex, new Color(1f, 0.22f, 0.16f, 0.95f), 3220);
                            threatRaidLines[th.threatId] = rlr;
                        }
                        rlr.gameObject.SetActive(true);
                        rlr.positionCount = 2;
                        rlr.SetPosition(0, new Vector3(curRaidPos.x, 0.62f, curRaidPos.z));
                        rlr.SetPosition(1, new Vector3(b.x, 0.62f, b.z));
                        rlr.startColor = new Color(1f, 0.22f, 0.16f, 0.96f);
                        rlr.endColor = new Color(1f, 0.45f, 0.14f, 0.72f);
                        if (rlr.material) rlr.material.mainTextureOffset = new Vector2(-Time.unscaledTime * 1.8f, 0f);

                        // Crimson directional arrow right ahead of the marching raid force!
                        if (!threatRaidArrows.TryGetValue(th.threatId, out var rArr) || !rArr)
                        {
                            rArr = BeeKingAssetRegistry.CreateFlightArrowObject(worldRoot, new Color(1f, 0.24f, 0.14f, 0.98f));
                            rArr.name = "RaidArrow_" + th.threatId;
                            threatRaidArrows[th.threatId] = rArr;
                        }
                        rArr.gameObject.SetActive(true);
                        Vector3 marchDir = (b - a);
                        marchDir.y = 0f;
                        if (marchDir.sqrMagnitude > 0.001f)
                        {
                            Vector3 dn = marchDir.normalized;
                            rArr.position = curRaidPos + dn * 1.15f + Vector3.up * 0.75f;
                            rArr.rotation = Quaternion.LookRotation(dn, Vector3.up);
                        }

                        int eta = Mathf.Max(1, Mathf.CeilToInt((1f - prog) * Mathf.Max(5f, th.marchTotalSeconds)));
                        string originName = BeeKingDefs.Nodes.TryGetValue(th.originStronghold, out var od) ? od.strongholdNameVi : "Ổ Địch";
                        string targetName = sim.GetColony(th.targetColony)?.nameVi ?? "Tổ Mẹ";
                        VisibleActiveRaids.Add(new VisibleRaidMarker
                        {
                            worldPos = curRaidPos,
                            originNameVi = originName,
                            targetNameVi = targetName,
                            etaSeconds = eta,
                            targetColony = th.targetColony
                        });
                    }
                    else
                    {
                        vis.position = NodePos(th.node) + new Vector3(1.1f, th.type == ThreatType.HornetHunter || th.type == ThreatType.HornetBoss ? 1.2f : 0.05f, 0.9f);
                        if (threatRaidLines.TryGetValue(th.threatId, out var rlr) && rlr) rlr.gameObject.SetActive(false);
                        if (threatRaidArrows.TryGetValue(th.threatId, out var rArr) && rArr) rArr.gameObject.SetActive(false);
                    }
                }
            }
            foreach (var k in new List<string>(threatVisuals.Keys))
            {
                if (!seenThreats.Contains(k))
                {
                    if (threatVisuals[k]) BeeKingDefs.SafeDestroy(threatVisuals[k].gameObject);
                    threatVisuals.Remove(k);
                    if (threatRaidLines.TryGetValue(k, out var rlr) && rlr) BeeKingDefs.SafeDestroy(rlr.gameObject);
                    threatRaidLines.Remove(k);
                    if (threatRaidArrows.TryGetValue(k, out var rArr) && rArr) BeeKingDefs.SafeDestroy(rArr.gameObject);
                    threatRaidArrows.Remove(k);
                }
            }

            if (questWayfinderRing)
            {
                var qNode = sim.GetNode(questTargetNode);
                bool showRing = qNode != null && qNode.discovered;
                questWayfinderRing.SetActive(showRing);
                if (showRing)
                {
                    questWayfinderRing.transform.position = NodePos(questTargetNode) + Vector3.up * 0.22f;
                    BeeKingAssetRegistry.SyncMultiLayerVfx(questWayfinderRing.transform, CombatVfxKind.AcidMortarTelegraph,
                        new Color(0.32f, 1f, 0.55f), Mathf.Repeat(Time.unscaledTime * 0.5f, 1f), 2.85f, true);
                }
            }

            UpdateBossTelegraph(bossTelegraph);
            UpdateValleyCamera();
        }

        void ApplyDawnSunriseLighting(float sunrise01)
        {
            float u = Mathf.Clamp01(sunrise01);
            if (valleyCamera)
                valleyCamera.backgroundColor = Color.Lerp(new Color(0.035f, 0.055f, 0.125f), new Color(0.16f, 0.28f, 0.18f), u);
            if (valleyFloorMat)
            {
                Color floorCol = Color.Lerp(new Color(0.28f, 0.39f, 0.54f), new Color(0.92f, 0.96f, 0.78f), u);
                valleyFloorMat.color = floorCol;
                if (valleyFloorMat.HasProperty("_BaseColor")) valleyFloorMat.SetColor("_BaseColor", floorCol);
            }
            if (valleySunLight)
            {
                valleySunLight.color = Color.Lerp(new Color(0.50f, 0.68f, 0.98f), new Color(1.0f, 0.91f, 0.64f), u);
                valleySunLight.intensity = Mathf.Lerp(0.96f, 1.88f, u);
                valleySunLight.transform.localRotation = Quaternion.Euler(Mathf.Lerp(20f, 46f, u), Mathf.Lerp(-68f, -24f, u), 0f);
            }
            if (valleyNightRimLight)
                valleyNightRimLight.intensity = Mathf.Lerp(0.42f, 0.0f, u);
        }

        public void SetAncientTreeSunriseForCapture(float sunrise01)
        {
            CurrentSunrise01 = Mathf.Clamp01(sunrise01);
            ApplyDawnSunriseLighting(CurrentSunrise01);
        }

        void UpdateBossTelegraph(bool active)
        {
            if (active && !bossDiveRing)
            {
                bossDiveRing = registry.CreateVfxRingObject(worldRoot, CombatVfxKind.BossSlashRing, new Color(1f, 0.25f, 0.18f, 0.88f), true).gameObject;
                bossDiveRing.transform.position = Vector3.Lerp(NodePos(NodeId.LycheeGarden), NodePos(NodeId.SharedDepot), 0.5f) + Vector3.up * 0.18f;
                bossDiveRing.transform.localScale = Vector3.one * 3.8f;
            }
            else if (!active && bossDiveRing) { BeeKingDefs.SafeDestroy(bossDiveRing); bossDiveRing = null; }
        }

        void UpdateValleyCamera()
        {
            if (!valleyCamera) return;
            float rtW = valleyCamera.targetTexture ? valleyCamera.targetTexture.width : Screen.width;
            float rtH = valleyCamera.targetTexture ? valleyCamera.targetTexture.height : Screen.height;
            valleyCamera.rect = new Rect(0f, 0f, 1f, 1f);
            float aspect = Mathf.Max(0.5f, rtW / Mathf.Max(1f, rtH));
            valleyCamera.aspect = aspect;
            valleyCamera.orthographic = true;
            valleyCamera.orthographicSize = OrthoSize;
            valleyCamera.transform.position = CameraFocus + new Vector3(0f, 20f, -17f);
            valleyCamera.transform.LookAt(CameraFocus + Vector3.up * 0.3f);
            valleyCamera.transform.position += valleyCamera.transform.right * (0.03f * OrthoSize * aspect);
        }

        void RunMacroShowcaseFrame()
        {
            float t = Time.time % 12f;
            Vector3 flowerPos = NodePos(NodeId.LonganGrove);
            Vector3 hivePos = NodePos(NodeId.MotherHive);
            if (!showcaseActor && registry.GetBeePrefab(BeeRole.Worker))
                showcaseActor = registry.InstantiateCombatBee(BeeRole.Worker, worldRoot, flowerPos, 0.9f, Quaternion.identity);
            if (showcaseActor)
            {
                if (t < 3f) { showcaseActor.position = flowerPos + new Vector3(-1.2f + t * 0.4f, 1.1f - t * 0.15f, -0.5f); showcaseActor.LookAt(flowerPos + Vector3.up * 0.5f); }
                else if (t < 7f) { showcaseActor.position = flowerPos + new Vector3(0f, 0.65f, 0f); BeeKingAssetRegistry.TryCrossFade(showcaseActor.GetComponentInChildren<Animator>(), "Hover", 0.1f); }
                else { float u = (t - 7f) / 5f; showcaseActor.position = Vector3.Lerp(flowerPos + Vector3.up * 0.7f, hivePos + Vector3.up * 1.4f, u); showcaseActor.LookAt(hivePos + Vector3.up * 1.4f); BeeKingAssetRegistry.TryCrossFade(showcaseActor.GetComponentInChildren<Animator>(), "Cruise", 0.1f); }
            }
            if (valleyCamera)
            {
                valleyCamera.rect = new Rect(0f, 0f, 1f, 1f); valleyCamera.orthographic = false; valleyCamera.fieldOfView = 38f;
                if (t < 7f) { valleyCamera.transform.position = flowerPos + new Vector3(-2.4f, 1.8f, -2.5f); valleyCamera.transform.LookAt(flowerPos + Vector3.up * 0.6f); }
                else { float u = (t - 7f) / 5f; valleyCamera.transform.position = Vector3.Lerp(flowerPos + Vector3.up * 1.8f, new Vector3(-4f, 11f, -15f), u); valleyCamera.transform.LookAt(Vector3.Lerp(flowerPos, hivePos, u * 0.6f)); }
            }
        }

        static Material MakeValleyLitMat(Color baseCol, Color emissive)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            m.color = baseCol;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.32f);
            if (emissive.maxColorComponent > 0.001f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissive);
            }
            return m;
        }

        public Vector3 ComputeSquadWorldPos(SquadData sq)
        {
            if (sq.routePath == null || sq.routePath.Count < 2 || sq.state == SquadState.DoingTask || sq.state == SquadState.Settling || sq.state == SquadState.InCombat)
                return NodePos(sq.currentNode);
            int idx = Mathf.Clamp(sq.routeIndex, 0, sq.routePath.Count - 2);
            Vector3 pos = Vector3.Lerp(NodePos(sq.routePath[idx]), NodePos(sq.routePath[idx + 1]), Mathf.Clamp01(sq.segmentProgress));
            pos.y += Mathf.Sin(Mathf.Clamp01(sq.segmentProgress) * Mathf.PI) * 0.45f;
            return pos;
        }

        Vector3 ComputeSquadDirection(SquadData sq)
        {
            if (sq.routePath == null || sq.routePath.Count < 2) return Vector3.forward;
            int idx = Mathf.Clamp(sq.routeIndex, 0, sq.routePath.Count - 2);
            return (NodePos(sq.routePath[idx + 1]) - NodePos(sq.routePath[idx])).normalized;
        }

        public Vector3 GetNodeWorldPosition(NodeId id) => NodePos(id);

        public void FocusOnWorldPosition(Vector3 worldPos)
        {
            CameraFocus = new Vector3(worldPos.x, 0f, worldPos.z);
            UpdateValleyCamera();
        }
    }
}
