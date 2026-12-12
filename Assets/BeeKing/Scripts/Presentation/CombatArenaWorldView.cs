using System.Collections.Generic;
using UnityEngine;
using BeeKing.Data;
using BeeKing.Simulation;

namespace BeeKing.Presentation
{
    public sealed class CombatArenaWorldView : MonoBehaviour
    {
        public BeeKingAssetRegistry registry;
        public Camera battleCamera;
        public Transform worldRoot;

        public string ActiveBattleId { get; private set; }
        public float BattleZoom { get; private set; } = 1.0f;
        public Vector2 BattlePanOffset { get; private set; } = Vector2.zero;

        public readonly List<VisibleCombatUnitInfo> VisibleUnits = new List<VisibleCombatUnitInfo>();

        readonly Dictionary<string, Transform> unitActors = new Dictionary<string, Transform>();
        readonly Dictionary<string, int> unitVisualSig = new Dictionary<string, int>();
        readonly Dictionary<string, Transform> projectileActors = new Dictionary<string, Transform>();
        readonly Dictionary<string, int> projectileKinds = new Dictionary<string, int>();
        readonly Dictionary<string, Transform> vfxActors = new Dictionary<string, Transform>();
        readonly Dictionary<string, CombatVfxKind> vfxKinds = new Dictionary<string, CombatVfxKind>();
        readonly Dictionary<int, Stack<Transform>> projPools = new Dictionary<int, Stack<Transform>>();
        readonly Dictionary<CombatVfxKind, Stack<Transform>> vfxPools = new Dictionary<CombatVfxKind, Stack<Transform>>();
        readonly HashSet<string> seenUnitsBuf = new HashSet<string>();
        readonly HashSet<string> seenProjBuf = new HashSet<string>();
        readonly HashSet<string> seenVfxBuf = new HashSet<string>();
        readonly List<string> removeKeysBuf = new List<string>();
        readonly List<Transform> ambientMotes = new List<Transform>();
        readonly List<Vector3> ambientMoteBase = new List<Vector3>();
        Material brookWaterMat;
        BattleKind builtStageKind = (BattleKind)(-1);
        int builtStageChapter = -1;
        float cameraShakeLeft;
        float cameraShakeMag;

        public void Initialize(BeeKingAssetRegistry reg, Camera cam)
        {
            registry = reg;
            battleCamera = cam;
            if (!worldRoot)
            {
                var go = new GameObject("CombatArenaWorld");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(0f, -500f, 0f);
                worldRoot = go.transform;
            }
            BuildStage(BattleKind.WildForestSkirmish, 1);
        }

        public void ZoomByDelta(float delta) => BattleZoom = Mathf.Clamp(BattleZoom - delta, 0.55f, 1.65f);
        public void SetZoomLevel(float z) => BattleZoom = Mathf.Clamp(z, 0.55f, 1.65f);
        public void ResetBattleCamera() { BattleZoom = 1.05f; BattlePanOffset = Vector2.zero; }

        public void PanByScreenDelta(Vector2 deltaPixels)
        {
            float scale = 0.015f * BattleZoom;
            BattlePanOffset += new Vector2(-deltaPixels.x, -deltaPixels.y) * scale;
            BattlePanOffset = new Vector2(Mathf.Clamp(BattlePanOffset.x, -5.5f, 5.5f), Mathf.Clamp(BattlePanOffset.y, -3.5f, 3.5f));
        }

        void BuildStage(BattleKind kind, int chapter = 1)
        {
            builtStageKind = kind;
            builtStageChapter = Mathf.Clamp(chapter, 1, 6);
            bool isNight = BeeKingDefs.IsNightChapter(builtStageChapter);
            if (battleCamera)
                battleCamera.backgroundColor = isNight ? new Color(0.035f, 0.055f, 0.125f) : new Color(0.14f, 0.20f, 0.14f);

            for (int i = worldRoot.childCount - 1; i >= 0; i--) BeeKingDefs.SafeDestroy(worldRoot.GetChild(i).gameObject);
            unitActors.Clear();
            unitVisualSig.Clear();
            projectileActors.Clear();
            projectileKinds.Clear();
            vfxActors.Clear();
            vfxKinds.Clear();
            projPools.Clear();
            vfxPools.Clear();
            ambientMotes.Clear();
            ambientMoteBase.Clear();
            brookWaterMat = null;

            // 1. Lush Textured Forest Meadow Battleground (Day Sunlit OR Night Moonlit!)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "ArenaFloor";
            BeeKingDefs.SafeDestroy(ground.GetComponent<Collider>());
            ground.transform.SetParent(worldRoot, false);
            ground.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            ground.transform.localScale = new Vector3(44f, 0.5f, 30f);
            var litSh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var meadowMat = new Material(litSh) { name = "ArenaMeadowFloorMat" };
            Color tint = isNight
                ? new Color(0.30f, 0.41f, 0.56f)
                : (kind == BattleKind.TerritorySiege ? new Color(0.86f, 0.90f, 0.74f) : new Color(0.88f, 0.96f, 0.82f));
            meadowMat.mainTexture = BeeKingAssetRegistry.GetLushMeadowGroundTex();
            meadowMat.mainTextureScale = new Vector2(11f, 8f);
            meadowMat.color = tint;
            if (meadowMat.HasProperty("_BaseMap"))
            {
                meadowMat.SetTexture("_BaseMap", BeeKingAssetRegistry.GetLushMeadowGroundTex());
                meadowMat.SetTextureScale("_BaseMap", meadowMat.mainTextureScale);
            }
            if (meadowMat.HasProperty("_BaseColor")) meadowMat.SetColor("_BaseColor", tint);
            if (meadowMat.HasProperty("_Smoothness")) meadowMat.SetFloat("_Smoothness", isNight ? 0.24f : 0.18f);
            ground.GetComponent<Renderer>().sharedMaterial = meadowMat;

            var sunGo = new GameObject(isNight ? "ArenaMoon" : "ArenaSun");
            sunGo.transform.SetParent(worldRoot, false);
            sunGo.transform.localRotation = Quaternion.Euler(42f, -28f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = isNight
                ? new Color(0.56f, 0.72f, 1.0f)
                : (kind == BattleKind.TerritorySiege ? new Color(1f, 0.88f, 0.70f) : new Color(1f, 0.95f, 0.80f));
            sun.intensity = isNight ? 1.02f : 1.72f;
            sun.shadows = LightShadows.Soft;

            if (isNight)
            {
                // Warm golden combat lantern fill + cool moonlit rim so bees & spiders pop dramatically at night!
                var lanternGo = new GameObject("ArenaNightLanternFill");
                lanternGo.transform.SetParent(worldRoot, false);
                lanternGo.transform.localPosition = new Vector3(0.5f, 4.4f, -1.2f);
                var ptL = lanternGo.AddComponent<Light>();
                ptL.type = LightType.Point;
                ptL.color = new Color(1.0f, 0.80f, 0.36f);
                ptL.intensity = 3.6f;
                ptL.range = 22f;
                ptL.shadows = LightShadows.None;

                var rimGo = new GameObject("ArenaNightRimFill");
                rimGo.transform.SetParent(worldRoot, false);
                rimGo.transform.localRotation = Quaternion.Euler(35f, 150f, 0f);
                var rimL = rimGo.AddComponent<Light>();
                rimL.type = LightType.Directional;
                rimL.color = new Color(0.38f, 0.54f, 0.90f);
                rimL.intensity = 0.44f;
                rimL.shadows = LightShadows.None;
            }

            // 2. Distant 3D Mountain Peaks & Cliff Ridges framing the Horizon!
            Vector3[] horizonMtns =
            {
                new Vector3(-13.5f, -0.1f, 12.2f), new Vector3(-5.2f, -0.1f, 13.4f),
                new Vector3(3.8f, -0.1f, 13.0f), new Vector3(12.8f, -0.1f, 11.8f)
            };
            for (int i = 0; i < horizonMtns.Length; i++)
            {
                var mPf = (i % 2 == 1 && registry.cliffRidgePrefab) ? registry.cliffRidgePrefab : registry.mountainPeakPrefab;
                BeeKingAssetRegistry.InstantiateNormalized(mPf, worldRoot, horizonMtns[i], 9.8f + (i % 2) * 2.0f, Quaternion.Euler(0f, i * 42f - 20f, 0f), true);
            }

            // 3. Shimmering Forest Stream along the Scenic Rear Meadow Edge!
            BuildArenaForestBrook();

            // 4. 100% Upright Forest Trees, Pines, Mossy Boulders, Ferns, Grass Tufts & Wildflowers!
            Vector3[] treeRing =
            {
                new Vector3(-10.8f, 0f, 7.6f), new Vector3(-5.8f, 0f, 8.2f), new Vector3(-0.4f, 0f, 8.5f),
                new Vector3(5.2f, 0f, 8.1f), new Vector3(10.6f, 0f, 7.2f),
                new Vector3(-11.4f, 0f, 1.8f), new Vector3(-10.2f, 0f, -4.6f), new Vector3(11.6f, 0f, -4.2f)
            };
            for (int i = 0; i < treeRing.Length; i++)
            {
                var tPf = (i % 3 == 2 && registry.buttressFigPrefab) ? registry.buttressFigPrefab
                        : (i % 2 == 0 ? registry.broadCanopyPrefab : registry.gardenTreePrefab);
                BeeKingAssetRegistry.InstantiateNormalized(tPf, worldRoot, treeRing[i], 4.2f + (i % 2) * 0.6f, Quaternion.Euler(0f, i * 53f, 0f), true);
                if (registry.mossBoulderPrefab && i % 2 == 0)
                    BeeKingAssetRegistry.InstantiateNormalized(registry.mossBoulderPrefab, worldRoot, treeRing[i] + new Vector3(1.3f, 0f, -0.9f), 1.45f, Quaternion.Euler(0f, i * 31f, 0f), true);
                if (registry.birdNestFernPrefab)
                    BeeKingAssetRegistry.InstantiateNormalized(registry.birdNestFernPrefab, worldRoot, treeRing[i] + new Vector3(-1.1f, 0f, -0.8f), 1.40f, Quaternion.Euler(0f, i * 67f, 0f), true);
            }

            // Foreground & Perimeter Wildflower + Lush Grass Accents (outside combat lanes!)
            Vector3[] floraPts =
            {
                new Vector3(-7.4f, 0f, 4.8f), new Vector3(-3.2f, 0f, 5.0f), new Vector3(2.8f, 0f, 4.9f), new Vector3(7.8f, 0f, 4.6f),
                new Vector3(-7.6f, 0f, -4.8f), new Vector3(-2.6f, 0f, -5.2f), new Vector3(3.4f, 0f, -5.0f), new Vector3(8.2f, 0f, -4.6f)
            };
            for (int i = 0; i < floraPts.Length; i++)
            {
                var flw = (i % 2 == 0 && registry.wildflowerStages != null && registry.wildflowerStages.Length > 1) ? registry.wildflowerStages[1]
                        : (registry.lycheeStages != null && registry.lycheeStages.Length > 1 ? registry.lycheeStages[1] : null);
                if (flw) BeeKingAssetRegistry.InstantiateNormalized(flw, worldRoot, floraPts[i], 1.65f, Quaternion.Euler(0f, i * 45f, 0f), true);
                if (registry.lushGrassPrefab)
                    BeeKingAssetRegistry.InstantiateNormalized(registry.lushGrassPrefab, worldRoot, floraPts[i] + new Vector3(0.95f, 0f, 0.35f), 1.25f, Quaternion.Euler(0f, i * 29f, 0f), true);
            }

            if (kind == BattleKind.TerritorySiege && registry.silkGatePrefab)
                BeeKingAssetRegistry.InstantiateNormalized(registry.silkGatePrefab, worldRoot, new Vector3(6.4f, 0f, 3.2f), 2.4f, Quaternion.Euler(0f, -35f, 0f), true);

            // 5. Ambient Sunlit Golden Pollen Motes (Day) OR Glowing Bioluminescent Fireflies (Night Chapters 2 & 5)!
            Color moteCol = isNight ? new Color(0.72f, 1.0f, 0.28f, 0.98f) : new Color(1f, 0.93f, 0.42f, 0.85f);
            var moteMat = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(null, moteCol, 3175);
            var fireflyHaloMat = isNight ? BeeKingAssetRegistry.CreateTransparentUnlitMaterial(BeeKingAssetRegistry.GetSoftGlowVfxTex(), new Color(0.68f, 1.0f, 0.32f, 0.56f), 3176) : null;
            int moteCount = isNight ? 28 : 18;
            for (int m = 0; m < moteCount; m++)
            {
                float a = (m / (float)moteCount) * Mathf.PI * 2f;
                Vector3 bp = new Vector3(Mathf.Cos(a) * (3.5f + (m % 4) * 2.1f), 1.05f + (m % 3) * 0.45f, Mathf.Sin(a) * (2.2f + (m % 3) * 1.6f));
                var mote = new GameObject((isNight ? "ArenaFirefly_" : "ArenaPollenMote_") + m);
                mote.transform.SetParent(worldRoot, false);
                mote.AddComponent<MeshFilter>().sharedMesh = BeeKingAssetRegistry.GetSparkDiamondMesh();
                mote.AddComponent<MeshRenderer>().sharedMaterial = moteMat;
                mote.transform.localPosition = bp;
                mote.transform.localScale = Vector3.one * (isNight ? 0.40f : 0.34f);
                if (isNight && fireflyHaloMat != null)
                {
                    var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    halo.name = "FireflyGlow";
                    BeeKingDefs.SafeDestroy(halo.GetComponent<Collider>());
                    halo.transform.SetParent(mote.transform, false);
                    halo.transform.localScale = Vector3.one * 1.9f;
                    halo.GetComponent<Renderer>().sharedMaterial = fireflyHaloMat;
                }
                ambientMotes.Add(mote.transform);
                ambientMoteBase.Add(bp);
            }
        }

        void BuildArenaForestBrook()
        {
            const int segs = 18;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float x = Mathf.Lerp(-15f, 15f, u);
                float z = 6.1f + Mathf.Sin(u * Mathf.PI * 2.2f) * 0.75f;
                verts.Add(new Vector3(x, 0.03f, z - 0.85f));
                verts.Add(new Vector3(x, 0.03f, z + 0.85f));
                uvs.Add(new Vector2(0f, u * 5f));
                uvs.Add(new Vector2(1f, u * 5f));
                if (i < segs)
                {
                    int b = i * 2;
                    tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                    tris.Add(b + 1); tris.Add(b + 2); tris.Add(b + 3);
                }
                if (i % 4 == 1 && registry.riverReedsPrefab)
                    BeeKingAssetRegistry.InstantiateNormalized(registry.riverReedsPrefab, worldRoot, new Vector3(x, 0f, z - 1.05f), 1.30f, Quaternion.Euler(0f, i * 37f, 0f), true);
                if (i % 6 == 3 && registry.waterLilyPrefab)
                    BeeKingAssetRegistry.InstantiateNormalized(registry.waterLilyPrefab, worldRoot, new Vector3(x, 0.04f, z), 0.90f, Quaternion.Euler(0f, i * 55f, 0f), true);
            }
            var brookGo = new GameObject("ArenaForestBrook");
            brookGo.transform.SetParent(worldRoot, false);
            var m = new Mesh { name = "ArenaBrookMesh" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            brookGo.AddComponent<MeshFilter>().sharedMesh = m;
            Color waterCol = BeeKingDefs.IsNightChapter(builtStageChapter) ? new Color(0.62f, 0.86f, 1.0f, 0.95f) : Color.white;
            brookWaterMat = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(BeeKingAssetRegistry.GetRiverRippleTex(), waterCol, 3020);
            brookGo.AddComponent<MeshRenderer>().sharedMaterial = brookWaterMat;
        }

        void ClearDynamicBattleActors()
        {
            foreach (var kv in unitActors)
                if (kv.Value) BeeKingDefs.SafeDestroy(kv.Value.gameObject);
            unitActors.Clear();
            unitVisualSig.Clear();

            foreach (var kv in projectileActors)
            {
                if (!kv.Value) continue;
                kv.Value.gameObject.SetActive(false);
                int pKind = projectileKinds.TryGetValue(kv.Key, out var pk) ? pk : 3;
                if (!projPools.TryGetValue(pKind, out var st)) projPools[pKind] = st = new Stack<Transform>();
                if (st.Count < 32) st.Push(kv.Value);
                else BeeKingDefs.SafeDestroy(kv.Value.gameObject);
            }
            projectileActors.Clear();
            projectileKinds.Clear();

            foreach (var kv in vfxActors)
            {
                if (!kv.Value) continue;
                kv.Value.gameObject.SetActive(false);
                var vk = vfxKinds.TryGetValue(kv.Key, out var kindVal) ? kindVal : CombatVfxKind.CritSpark;
                if (!vfxPools.TryGetValue(vk, out var st)) vfxPools[vk] = st = new Stack<Transform>();
                if (st.Count < 24) st.Push(kv.Value);
                else BeeKingDefs.SafeDestroy(kv.Value.gameObject);
            }
            vfxActors.Clear();
            vfxKinds.Clear();
        }

        public void SyncView(SwarmBattle battle, bool isActiveView)
        {
            worldRoot.gameObject.SetActive(isActiveView);
            VisibleUnits.Clear();
            if (!isActiveView || battle == null)
            {
                if (unitActors.Count > 0 || projectileActors.Count > 0 || vfxActors.Count > 0)
                    ClearDynamicBattleActors();
                ActiveBattleId = null;
                return;
            }

            if (ActiveBattleId != battle.battleId)
            {
                ClearDynamicBattleActors();
                ActiveBattleId = battle.battleId;
                ResetBattleCamera();
            }
            int bCh = Mathf.Clamp(battle.chapter, 1, 6);
            if (builtStageKind != battle.kind || builtStageChapter != bCh) BuildStage(battle.kind, bCh);
            if (battleCamera)
                battleCamera.backgroundColor = BeeKingDefs.IsNightChapter(bCh) ? new Color(0.035f, 0.055f, 0.125f) : new Color(0.14f, 0.20f, 0.14f);

            float animT = BeeKingDefs.VisualTime;
            if (brookWaterMat)
            {
                Vector2 off = new Vector2(0f, -animT * 0.25f);
                brookWaterMat.mainTextureOffset = off;
                if (brookWaterMat.HasProperty("_BaseMap")) brookWaterMat.SetTextureOffset("_BaseMap", off);
            }
            for (int m = 0; m < ambientMotes.Count; m++)
            {
                var tr = ambientMotes[m];
                if (!tr) continue;
                Vector3 bp = ambientMoteBase[m];
                tr.localPosition = bp + new Vector3(Mathf.Sin(animT * 1.1f + m) * 0.35f, Mathf.Cos(animT * 1.5f + m) * 0.18f, Mathf.Cos(animT * 0.9f + m) * 0.35f);
                tr.localRotation = Quaternion.Euler(0f, animT * 50f + m * 25f, 0f);
            }

            seenUnitsBuf.Clear();
            foreach (var u in battle.units)
            {
                seenUnitsBuf.Add(u.unitId);
                int sig = u.isStructure ? -1 : (u.isPlayer ? (int)u.beeRole : 1000 + (int)u.enemyType);
                if (unitActors.TryGetValue(u.unitId, out var existingVis) && existingVis &&
                    unitVisualSig.TryGetValue(u.unitId, out int oldSig) && oldSig != sig)
                {
                    BeeKingDefs.SafeDestroy(existingVis.gameObject);
                    unitActors.Remove(u.unitId);
                    unitVisualSig.Remove(u.unitId);
                }
                if (!unitActors.TryGetValue(u.unitId, out var vis) || !vis)
                {
                    if (u.isStructure)
                    {
                        // Sculpted PBR Dark-Chitin & Bio-Crystal Enemy Stronghold Core (clean, NO ground ring!)
                        var corePf = registry.enemyStrongholdCorePrefab ? registry.enemyStrongholdCorePrefab : registry.motherTreePrefab;
                        vis = BeeKingAssetRegistry.InstantiateNormalized(corePf, worldRoot, Vector3.zero, 3.25f, Quaternion.Euler(0f, -35f, 0f), true);
                    }
                    else if (u.isPlayer)
                    {
                        float w = u.beeRole == BeeRole.ArmorTank ? 1.32f : u.beeRole == BeeRole.Guard ? 1.15f : u.beeRole == BeeRole.VenomSpitter || u.beeRole == BeeRole.PollenMage ? 1.08f : 1.0f;
                        vis = registry.InstantiateCombatBee(u.beeRole, worldRoot, Vector3.zero, w, Quaternion.identity);
                        var stunHalo = registry.CreateVfxRingObject(vis, CombatVfxKind.StunHalo, new Color(1f, 0.90f, 0.22f, 0.95f), true);
                        stunHalo.name = "UnitStunHalo";
                        stunHalo.localPosition = new Vector3(0f, 0.92f, 0f);
                        stunHalo.gameObject.SetActive(false);
                    }
                    else
                    {
                        bool isBoss = SwarmCombatEngine.IsBossType(u.enemyType);
                        bool isFlyingEnemy = u.enemyType == ThreatType.HornetHunter || u.enemyType == ThreatType.HornetBoss || u.enemyType == ThreatType.DragonflyMiniBoss || u.enemyType == ThreatType.RivalColony;
                        float w = u.enemyType == ThreatType.HornetBoss ? 3.05f : (isBoss ? 2.65f : 1.28f);
                        vis = BeeKingAssetRegistry.InstantiateNormalized(registry.GetThreatPrefab(u.enemyType), worldRoot, Vector3.zero, w, Quaternion.identity, !isFlyingEnemy);
                    }
                    unitActors[u.unitId] = vis;
                    unitVisualSig[u.unitId] = sig;
                }

                if (vis)
                {
                    bool isFlying = u.isPlayer || u.enemyType == ThreatType.HornetHunter || u.enemyType == ThreatType.HornetBoss || u.enemyType == ThreatType.DragonflyMiniBoss || u.enemyType == ThreatType.RivalColony;
                    float hoverY = u.isStructure ? 0f : (isFlying ? 0.92f + 0.10f * Mathf.Sin(animT * 6.5f + u.slotIndex * 0.9f) : 0.02f);
                    float deathTilt = u.isDying ? u.deathProgress * 180f : 0f;
                    float drop = u.isDying ? u.deathProgress * (isFlying ? 0.72f : 0.10f) : 0f;
                    float scale = u.isDying ? Mathf.Lerp(1f, 0.30f, u.deathProgress) : (u.armorBuffLeft > 0f ? 1.12f : (u.fervorLeft > 0f ? 1.07f : 1f));

                    float lungePitch = u.attackAnimLeft > 0f && !u.isStructure ? Mathf.Sin((u.attackAnimLeft / 0.62f) * Mathf.PI) * 18f : 0f;
                    float stunWobble = u.stunLeft > 0f && !u.isDying ? Mathf.Sin(animT * 24f + u.slotIndex) * 16f : 0f;
                    float hitShake = (u.hitFlashLeft > 0f || u.stunLeft > 0f) ? Mathf.Sin(animT * 55f) * (u.hitFlashLeft > 0f ? 0.06f : 0.035f) : 0f;

                    vis.localPosition = new Vector3(u.pos.x + hitShake, Mathf.Max(0.02f, hoverY - drop), u.pos.y);
                    if (!u.isStructure)
                    {
                        Vector3 look = new Vector3(u.facing.x, 0f, u.facing.y);
                        if (look.sqrMagnitude > 0.001f)
                            vis.localRotation = Quaternion.LookRotation(look.normalized, Vector3.up) * Quaternion.Euler(lungePitch, 0f, deathTilt + stunWobble);

                        var stunHalo = vis.Find("UnitStunHalo");
                        if (stunHalo)
                        {
                            bool showStun = !u.isDying && u.stunLeft > 0f;
                            if (stunHalo.gameObject.activeSelf != showStun) stunHalo.gameObject.SetActive(showStun);
                            if (showStun)
                                BeeKingAssetRegistry.SyncMultiLayerVfx(stunHalo, CombatVfxKind.StunHalo, new Color(1f, 0.90f, 0.22f), Mathf.Repeat(animT * 1.4f, 1f), 1.15f, true);
                        }
                    }
                    float squashY = u.hitFlashLeft > 0f && !u.isDying && !u.isStructure
                        ? Mathf.Lerp(1f, 0.84f, Mathf.Clamp01(u.hitFlashLeft / 0.24f))
                        : 1f;
                    float stretchXZ = u.hitFlashLeft > 0f && !u.isDying && !u.isStructure
                        ? Mathf.Lerp(1f, 1.14f, Mathf.Clamp01(u.hitFlashLeft / 0.24f))
                        : 1f;
                    vis.localScale = new Vector3(scale * stretchXZ, scale * squashY, scale * stretchXZ);
                    BeeKingJuiceSystem.ApplyUnitHitFlash(vis, u.hitFlashLeft);

                    var anim = vis.GetComponentInChildren<Animator>();
                    if (anim && u.isPlayer)
                    {
                        string clip = u.attackAnimLeft > 0f ? "Escort"
                            : (u.beeRole == BeeRole.Guard || u.beeRole == BeeRole.ArmorTank) ? "Guard_Stance"
                            : (u.beeRole == BeeRole.VenomSpitter || u.beeRole == BeeRole.PollenMage) ? "Hover"
                            : "Cruise";
                        BeeKingAssetRegistry.TryCrossFade(anim, clip, 0.10f);
                    }
                    var motion = vis.GetComponentInChildren<FlowerKingdom.InsectMotion>();
                    if (motion)
                    {
                        motion.SetMode(u.hitFlashLeft > 0f ? FlowerKingdom.InsectMotion.Mode.Hit :
                                       (u.attackAnimLeft > 0f || u.skillTelegraphActive) ? FlowerKingdom.InsectMotion.Mode.Attack :
                                       isFlying ? FlowerKingdom.InsectMotion.Mode.Fly : FlowerKingdom.InsectMotion.Mode.Walk);
                    }

                    if (!u.isDying)
                        VisibleUnits.Add(new VisibleCombatUnitInfo { worldHeadPos = vis.position + Vector3.up * (u.isStructure ? 2.65f : 1.25f), unit = u });
                }
            }

            removeKeysBuf.Clear();
            foreach (var k in unitActors.Keys)
                if (!seenUnitsBuf.Contains(k)) removeKeysBuf.Add(k);
            for (int i = 0; i < removeKeysBuf.Count; i++)
            {
                string k = removeKeysBuf[i];
                if (unitActors[k]) BeeKingDefs.SafeDestroy(unitActors[k].gameObject);
                unitActors.Remove(k);
                unitVisualSig.Remove(k);
            }

            // Sync Pooled Multi-Layer Projectiles (zero-alloc reuse across shots!)
            seenProjBuf.Clear();
            foreach (var pj in battle.projectiles)
            {
                seenProjBuf.Add(pj.projId);
                int pKind = pj.isPollenHeal ? 0 : (pj.isWindDart ? 1 : (pj.isEnemyAcid ? 2 : 3));
                if (projectileActors.TryGetValue(pj.projId, out var existingProj) && existingProj &&
                    projectileKinds.TryGetValue(pj.projId, out int oldPKind) && oldPKind != pKind)
                {
                    existingProj.gameObject.SetActive(false);
                    if (!projPools.TryGetValue(oldPKind, out var oldSt)) projPools[oldPKind] = oldSt = new Stack<Transform>();
                    if (oldSt.Count < 32) oldSt.Push(existingProj);
                    else BeeKingDefs.SafeDestroy(existingProj.gameObject);
                    projectileActors.Remove(pj.projId);
                    projectileKinds.Remove(pj.projId);
                }
                if (!projectileActors.TryGetValue(pj.projId, out var pVis) || !pVis)
                {
                    if (projPools.TryGetValue(pKind, out var poolStack) && poolStack.Count > 0)
                    {
                        pVis = poolStack.Pop();
                        if (pVis) pVis.gameObject.SetActive(true);
                    }
                    if (!pVis)
                    {
                        var holder = new GameObject("CombatProjectile");
                        holder.transform.SetParent(worldRoot, false);
                        Color pCol = pj.isPollenHeal ? new Color(1f, 0.90f, 0.25f, 1f)
                                   : pj.isWindDart ? new Color(0.20f, 0.96f, 0.98f, 1f)
                                   : pj.isEnemyAcid ? new Color(1f, 0.34f, 0.18f, 1f)
                                   : new Color(0.24f, 0.98f, 0.44f, 1f);
                        if (pj.isPollenHeal)
                            BeeKingAssetRegistry.CreatePollenBombObject(holder.transform, pCol, 1.35f);
                        else if (pj.isVenom || pj.isEnemyAcid)
                            BeeKingAssetRegistry.CreateVenomDropletObject(holder.transform, pCol, pj.isEnemyAcid ? 1.25f : 1.15f);
                        else
                            BeeKingAssetRegistry.CreateVenomNeedleObject(holder.transform, pCol, 1.30f);
                        pVis = holder.transform;
                    }
                    projectileActors[pj.projId] = pVis;
                    projectileKinds[pj.projId] = pKind;
                }
                Vector2 p = Vector2.Lerp(pj.startPos, pj.endPos, Mathf.Clamp01(pj.progress));
                float arcHeight = pj.isPollenHeal ? 2.25f : (pj.isVenom ? 0.68f : 0.46f);
                float arc = Mathf.Sin(Mathf.Clamp01(pj.progress) * Mathf.PI) * arcHeight;
                pVis.localPosition = new Vector3(p.x, 0.96f + arc, p.y);
                Vector2 dir = pj.endPos - pj.startPos;
                if (pj.isPollenHeal)
                    pVis.localRotation = Quaternion.Euler(pj.progress * 360f, pj.progress * 240f, 0f);
                else if (dir.sqrMagnitude > 0.001f)
                {
                    float pitch = -Mathf.Cos(Mathf.Clamp01(pj.progress) * Mathf.PI) * 0.28f;
                    pVis.localRotation = Quaternion.LookRotation(new Vector3(dir.x, pitch * dir.magnitude, dir.y).normalized);
                }
            }
            removeKeysBuf.Clear();
            foreach (var k in projectileActors.Keys)
                if (!seenProjBuf.Contains(k)) removeKeysBuf.Add(k);
            for (int i = 0; i < removeKeysBuf.Count; i++)
            {
                string k = removeKeysBuf[i];
                var tr = projectileActors[k];
                if (tr)
                {
                    tr.gameObject.SetActive(false);
                    int pKind = projectileKinds.TryGetValue(k, out var pk) ? pk : 3;
                    if (!projPools.TryGetValue(pKind, out var st)) projPools[pKind] = st = new Stack<Transform>();
                    if (st.Count < 32) st.Push(tr);
                    else BeeKingDefs.SafeDestroy(tr.gameObject);
                }
                projectileActors.Remove(k);
                projectileKinds.Remove(k);
            }

            // Sync Pooled Multi-Layer 3D Combat VFX!
            seenVfxBuf.Clear();
            foreach (var v in battle.vfxEvents)
            {
                if (v.kind == CombatVfxKind.VenomBeam) continue;
                seenVfxBuf.Add(v.vfxId);
                if (!vfxActors.TryGetValue(v.vfxId, out var vVis) || !vVis)
                {
                    if (vfxPools.TryGetValue(v.kind, out var vStack) && vStack.Count > 0)
                    {
                        vVis = vStack.Pop();
                        if (vVis) vVis.gameObject.SetActive(true);
                    }
                    if (!vVis)
                        vVis = registry.CreateVfxRingObject(worldRoot, v.kind, v.color, true);
                    vfxActors[v.vfxId] = vVis;
                    vfxKinds[v.vfxId] = v.kind;
                    // Trigger tactile camera shake when heavy Boss skills erupt!
                    if (v.kind == CombatVfxKind.GlobalStunStorm) { cameraShakeLeft = 0.46f; cameraShakeMag = 0.40f; }
                    else if (v.kind == CombatVfxKind.BeetleShockwave || v.kind == CombatVfxKind.HornetImperialDive) { cameraShakeLeft = Mathf.Max(cameraShakeLeft, 0.28f); cameraShakeMag = Mathf.Max(cameraShakeMag, 0.22f); }
                    else if (v.kind == CombatVfxKind.BossSlashRing || v.kind == CombatVfxKind.AcidMortarBlast) { cameraShakeLeft = Mathf.Max(cameraShakeLeft, 0.16f); cameraShakeMag = Mathf.Max(cameraShakeMag, 0.12f); }
                }
                float u = Mathf.Clamp01(v.age / Mathf.Max(0.05f, v.duration));
                vVis.localPosition = new Vector3(v.worldPos.x, 0.16f, v.worldPos.y);
                BeeKingAssetRegistry.SyncMultiLayerVfx(vVis, v.kind, v.color, u, v.radius * 2.0f, true);
            }
            removeKeysBuf.Clear();
            foreach (var k in vfxActors.Keys)
                if (!seenVfxBuf.Contains(k)) removeKeysBuf.Add(k);
            for (int i = 0; i < removeKeysBuf.Count; i++)
            {
                string k = removeKeysBuf[i];
                var tr = vfxActors[k];
                if (tr)
                {
                    tr.gameObject.SetActive(false);
                    var vk = vfxKinds.TryGetValue(k, out var kindVal) ? kindVal : CombatVfxKind.CritSpark;
                    if (!vfxPools.TryGetValue(vk, out var st)) vfxPools[vk] = st = new Stack<Transform>();
                    if (st.Count < 24) st.Push(tr);
                    else BeeKingDefs.SafeDestroy(tr.gameObject);
                }
                vfxActors.Remove(k);
                vfxKinds.Remove(k);
            }

            UpdateBattleCamera();
        }

        void UpdateBattleCamera()
        {
            if (!battleCamera) return;
            battleCamera.rect = new Rect(0f, 0f, 1f, 1f);
            float rtW = battleCamera.targetTexture ? battleCamera.targetTexture.width : Screen.width;
            float rtH = battleCamera.targetTexture ? battleCamera.targetTexture.height : Screen.height;
            battleCamera.aspect = Mathf.Max(0.5f, rtW / Mathf.Max(1f, rtH));
            battleCamera.orthographic = false;
            battleCamera.fieldOfView = Mathf.Lerp(32f, 46f, (BattleZoom - 0.55f) / 1.10f);

            Vector3 focus = worldRoot.position + new Vector3(2.15f + BattlePanOffset.x, 0.55f, BattlePanOffset.y);
            Vector3 offset = new Vector3(-0.3f, 8.8f, -15.4f) * BattleZoom;
            Vector3 shakeOff = Vector3.zero;
            if (cameraShakeLeft > 0f)
            {
                if (Application.isPlaying || BeeKingDefs.VisualDeltaOverride > 0f) cameraShakeLeft = Mathf.Max(0f, cameraShakeLeft - (BeeKingDefs.VisualDeltaOverride > 0f ? BeeKingDefs.VisualDeltaOverride : Time.unscaledDeltaTime));
                float t = BeeKingDefs.VisualTime * 52f;
                float amp = cameraShakeMag * Mathf.Clamp01(cameraShakeLeft / 0.35f);
                shakeOff = new Vector3(Mathf.Sin(t) * amp, Mathf.Cos(t * 1.3f) * amp * 0.65f, 0f);
                if (cameraShakeLeft <= 0f) cameraShakeMag = 0f;
            }
            battleCamera.transform.position = focus + offset + shakeOff;
            battleCamera.transform.LookAt(focus + shakeOff * 0.35f);
        }
    }
}
