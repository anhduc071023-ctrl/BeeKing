using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BeeKing.Data;
using BeeKing.Simulation;

namespace BeeKing.Presentation
{
    public struct VisibleCombatUnitInfo
    {
        public Vector3 worldHeadPos;
        public CombatUnitState unit;
    }

    public sealed class HiveCutawayWorldView : MonoBehaviour
    {
        public BeeKingAssetRegistry registry;
        public Camera hiveCamera;
        public Transform worldRoot;

        public NodeId ActiveColonyId { get; private set; } = NodeId.MotherHive;
        public int ActiveTier { get; private set; } = 1;
        public int SelectedCell { get; private set; } = 0;
        public bool ZoomedCell { get; private set; }
        public Vector2 PanOffset { get; private set; }
        public bool OverviewAllTiers { get; private set; }

        // Both Hive Tiers (Tầng 1 & Tầng 2) share the EXACT same 19-cell hexagonal TrunkSection architecture!
        readonly Transform[][] tierSlots = { new Transform[19], new Transform[19] };
        readonly GameObject[][] tierRoomVisuals = { new GameObject[19], new GameObject[19] };
        readonly GameObject[][] tierBroodVisuals = { new GameObject[19], new GameObject[19] };
        readonly GameObject[][] tierBorerVisuals = { new GameObject[19], new GameObject[19] };
        readonly int[][] prevRoomStamp = { new int[19], new int[19] };
        readonly int[][] prevBroodStage = { new int[19], new int[19] };
        readonly bool[][] prevBorerFlag = { new bool[19], new bool[19] };
        readonly Transform[] tierGroups = new Transform[2];
        readonly GameObject[] tierShafts = new GameObject[1];

        readonly List<Transform> residentBees = new List<Transform>();
        readonly List<BeeRole> residentRoles = new List<BeeRole>();
        readonly List<Vector2> residentHomes = new List<Vector2>();
        readonly List<Transform> foragerStreamBees = new List<Transform>();
        readonly List<GameObject> foragerCargos = new List<GameObject>();
        readonly List<bool> foragerIsPollen = new List<bool>();
        readonly List<GameObject> healingRings = new List<GameObject>();
        readonly List<GameObject> pendingLarvaCocoons = new List<GameObject>();
        int prevLarvaVisualStamp = -1;
        GameObject hiveEntranceMarker;

        // Inside-hive live SwarmCombat visuals
        readonly Dictionary<string, Transform> battleActors = new Dictionary<string, Transform>();
        readonly Dictionary<string, GameObject> carriedLarvaVisuals = new Dictionary<string, GameObject>();
        readonly Dictionary<string, Transform> activeProjectiles = new Dictionary<string, Transform>();
        readonly Dictionary<string, Transform> activeVfx = new Dictionary<string, Transform>();
        public readonly List<VisibleCombatUnitInfo> VisibleBattleUnits = new List<VisibleCombatUnitInfo>();
        public SwarmBattle ActiveHiveBattle { get; private set; }

        GameObject selectionRing;
        GameObject questBeaconRing;
        int questTargetTier = -1, questTargetCell = -1;
        int prevRosterStamp = -1;
        int cachedUnlockedTiers = 1;
        NodeId builtForColony = (NodeId)(-1);

        public void Initialize(BeeKingAssetRegistry reg, Camera cam)
        {
            registry = reg;
            hiveCamera = cam;
            if (!worldRoot)
            {
                var go = new GameObject("HiveCutawayWorld");
                go.transform.SetParent(transform, false);
                worldRoot = go.transform;
            }
            BuildStaticShell();
        }

        void BuildStaticShell()
        {
            for (int i = worldRoot.childCount - 1; i >= 0; i--) BeeKingDefs.SafeDestroy(worldRoot.GetChild(i).gameObject);
            battleActors.Clear(); carriedLarvaVisuals.Clear(); activeProjectiles.Clear(); activeVfx.Clear();
            residentBees.Clear(); residentRoles.Clear(); residentHomes.Clear();
            foragerStreamBees.Clear(); foragerCargos.Clear(); foragerIsPollen.Clear();
            healingRings.Clear(); pendingLarvaCocoons.Clear(); prevLarvaVisualStamp = -1; prevRosterStamp = -1;

            var sunGo = new GameObject("HiveSunLight");
            sunGo.transform.SetParent(worldRoot, false);
            sunGo.transform.localRotation = Quaternion.Euler(28f, -32f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.91f, 0.75f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;

            Color[] tierGlowColors =
            {
                new Color(1f, 0.80f, 0.38f),  // Tier 1: Sunlit honey amber
                new Color(1f, 0.68f, 0.28f)   // Tier 2: Deep royal honey sanctuary
            };

            for (int t = 1; t <= BeeKingDefs.MaxHiveTiers; t++)
            {
                int ti = t - 1;
                float yCenter = -ti * BeeKingDefs.TierVerticalSpacing;
                var grp = new GameObject($"TierGroup_{t}").transform;
                grp.SetParent(worldRoot, false);
                grp.localPosition = Vector3.zero;
                tierGroups[ti] = grp;

                // IDENTICAL 1:1 TrunkSection architecture on ALL 3 tiers!
                if (registry.trunkSectionPrefab)
                {
                    var trunk = Instantiate(registry.trunkSectionPrefab, grp, false);
                    trunk.name = $"TrunkSection_T{t}";
                    trunk.transform.localPosition = new Vector3(0f, yCenter, 0f);
                    trunk.transform.localScale = Vector3.one;
                }

                var lightGo = new GameObject($"TierGlow_{t}");
                lightGo.transform.SetParent(grp, false);
                lightGo.transform.localPosition = new Vector3(0f, yCenter, -5.2f);
                var pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = tierGlowColors[ti];
                pt.range = 20f;
                pt.intensity = 2.6f;

                for (int i = 0; i < 19; i++)
                {
                    var slot = new GameObject($"CombCell_{t}_{i}").transform;
                    slot.SetParent(grp, false);
                    Vector2 pos = BeeKingDefs.TierCellWorldPos(t, i);
                    slot.localPosition = new Vector3(pos.x, pos.y, 0f);
                    tierSlots[ti][i] = slot;
                    if (registry.combCellPrefab) Instantiate(registry.combCellPrefab, slot, false);

                    // Generous full-hex BoxCollider so clicking ANYWHERE on an empty cell selects it directly!
                    var box = slot.gameObject.AddComponent<BoxCollider>();
                    box.size = new Vector3(1.36f, 1.36f, 0.70f);
                    box.center = new Vector3(0f, 0f, -0.25f);

                    prevRoomStamp[ti][i] = -99;
                    prevBroodStage[ti][i] = -99;
                    prevBorerFlag[ti][i] = false;
                }

                // Vertical wooden Hive Shaft connecting Tier t-1 to Tier t
                if (t >= 2)
                {
                    var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    shaft.name = $"HiveShaft_T{t - 1}_T{t}";
                    BeeKingDefs.SafeDestroy(shaft.GetComponent<Collider>());
                    shaft.transform.SetParent(worldRoot, false);
                    shaft.transform.localPosition = new Vector3(0f, yCenter + BeeKingDefs.TierVerticalSpacing * 0.5f, 0.35f);
                    shaft.transform.localScale = new Vector3(2.8f, 4.4f, 0.6f);
                    shaft.GetComponent<Renderer>().sharedMaterial =
                        BeeKingAssetRegistry.CreateTransparentUnlitMaterial(null, new Color(0.28f, 0.17f, 0.09f, 1f), 2050);
                    tierShafts[t - 2] = shaft;
                }
            }

            selectionRing = GameObject.CreatePrimitive(PrimitiveType.Quad);
            selectionRing.name = "CellSelectionRing";
            BeeKingDefs.SafeDestroy(selectionRing.GetComponent<Collider>());
            selectionRing.transform.SetParent(worldRoot, false);
            selectionRing.transform.localScale = Vector3.one * 1.58f;
            selectionRing.GetComponent<Renderer>().sharedMaterial =
                BeeKingAssetRegistry.CreateTransparentUnlitMaterial(registry.shieldRingTex, new Color(1f, 0.85f, 0.28f, 0.95f), 3100);

            questBeaconRing = GameObject.CreatePrimitive(PrimitiveType.Quad);
            questBeaconRing.name = "QuestBeaconRing";
            BeeKingDefs.SafeDestroy(questBeaconRing.GetComponent<Collider>());
            questBeaconRing.transform.SetParent(worldRoot, false);
            questBeaconRing.transform.localScale = Vector3.one * 1.92f;
            questBeaconRing.GetComponent<Renderer>().sharedMaterial =
                BeeKingAssetRegistry.CreateTransparentUnlitMaterial(registry.dangerRingTex, new Color(0.28f, 1f, 0.52f, 0.95f), 3120);
            questBeaconRing.SetActive(false);

            // Visible Hive Entrance Archway ("Cửa Tổ") at lower-left Tier 1 opening
            hiveEntranceMarker = GameObject.CreatePrimitive(PrimitiveType.Quad);
            hiveEntranceMarker.name = "HiveEntrancePortal";
            BeeKingDefs.SafeDestroy(hiveEntranceMarker.GetComponent<Collider>());
            hiveEntranceMarker.transform.SetParent(worldRoot, false);
            hiveEntranceMarker.transform.localPosition = new Vector3(-4.55f, -3.35f, -0.55f);
            hiveEntranceMarker.transform.localScale = new Vector3(1.85f, 1.45f, 1f);
            hiveEntranceMarker.GetComponent<Renderer>().sharedMaterial =
                BeeKingAssetRegistry.CreateTransparentUnlitMaterial(registry.shieldRingTex, new Color(0.98f, 0.78f, 0.28f, 0.85f), 3090);
        }

        // Exact 2D cutaway orientation: +Z nose points strictly along dirXY, +Y dorsal back faces camera (-Z)!
        public static Quaternion CutawayRotation(Vector2 dirXY, float rollDeg = 0f, float deathFlipDeg = 0f)
        {
            Vector3 fwd = dirXY.sqrMagnitude > 0.0001f ? new Vector3(dirXY.x, dirXY.y, 0f).normalized : Vector3.right;
            Quaternion look = Quaternion.LookRotation(fwd, Vector3.back);
            if (Mathf.Abs(rollDeg) > 0.01f || Mathf.Abs(deathFlipDeg) > 0.01f)
                look *= Quaternion.Euler(deathFlipDeg, 0f, rollDeg);
            return look;
        }

        public void SetActiveColony(NodeId colonyId)
        {
            if (ActiveColonyId == colonyId && builtForColony == colonyId) return;
            ActiveColonyId = colonyId; builtForColony = colonyId;
            ActiveTier = 1; SelectedCell = 0; ZoomedCell = false; PanOffset = Vector2.zero;
            for (int ti = 0; ti < BeeKingDefs.MaxHiveTiers; ti++)
                for (int i = 0; i < 19; i++) { prevRoomStamp[ti][i] = -99; prevBroodStage[ti][i] = -99; }
            prevRosterStamp = -1;
        }

        public void SelectCell(int cellIdx) => SelectTierAndCell(ActiveTier, cellIdx);

        public void SelectTierAndCell(int tier, int cellIdx)
        {
            ActiveTier = Mathf.Clamp(tier, 1, BeeKingDefs.MaxHiveTiers);
            SelectedCell = Mathf.Clamp(cellIdx, 0, 18);
            OverviewAllTiers = false;
            battleCameraManualPan = true;
        }

        // Smoothly pans & locks the Hive camera directly onto the active Inside-Hive combat clash (NEVER staring at the Queen in an empty tier!)
        bool battleCameraManualPan;
        string trackedBattleId = "";

        public void FocusOnHiveBattle(SwarmBattle bat)
        {
            if (bat == null) return;
            SetActiveColony(bat.homeColony);
            ActiveTier = 1; // Inside-Hive defense clash always occurs at Tier 1 entrance & upper chambers!
            OverviewAllTiers = false;
            ZoomedCell = false;
            battleCameraManualPan = false;
            trackedBattleId = bat.battleId;
            Vector2 clash = bat.GetCombatFocusPos();
            PanOffset = new Vector2(Mathf.Clamp(clash.x, -3.2f, 3.2f), Mathf.Clamp(clash.y, -2.8f, 2.8f));
        }

        public void SetOverviewAllTiers(bool overview)
        {
            OverviewAllTiers = overview;
            ZoomedCell = false;
            PanOffset = Vector2.zero;
            battleCameraManualPan = true;
        }

        public void SetQuestBeacon(int tier, int cellIdx) { questTargetTier = tier; questTargetCell = cellIdx; }
        public void ToggleZoom() { ZoomedCell = !ZoomedCell; OverviewAllTiers = false; PanOffset = Vector2.zero; battleCameraManualPan = true; }
        public void SetZoom(bool zoomed) { ZoomedCell = zoomed; if (!zoomed) PanOffset = Vector2.zero; battleCameraManualPan = true; }

        public void PanByScreenDelta(Vector2 deltaPixels)
        {
            if (!hiveCamera) return;
            battleCameraManualPan = true;
            float worldPerPixel = (hiveCamera.orthographicSize * 2f) / Mathf.Max(200f, Screen.height);
            PanOffset += new Vector2(-deltaPixels.x, -deltaPixels.y) * worldPerPixel;
            PanOffset = new Vector2(Mathf.Clamp(PanOffset.x, -5.5f, 5.5f), Mathf.Clamp(PanOffset.y, -18f, 5f));
        }

        public void SpawnHatchVisual(NodeId colonyId, int cellIdx, OrderType order)
        {
            if (!Application.isPlaying || !gameObject.activeInHierarchy || colonyId != ActiveColonyId) return;
            BeeRole role = order == OrderType.Guard ? BeeRole.Guard :
                           order == OrderType.VenomSpitter ? BeeRole.VenomSpitter :
                           order == OrderType.ArmorTank ? BeeRole.ArmorTank :
                           order == OrderType.WindAssassin ? BeeRole.WindAssassin :
                           order == OrderType.PollenMage ? BeeRole.PollenMage :
                           order == OrderType.Scout ? BeeRole.Scout :
                           order == OrderType.YoungQueen ? BeeRole.YoungQueen : BeeRole.Worker;
            int count = BeeKingDefs.Roles[role].batchCount;
            for (int k = 0; k < count; k++) StartCoroutine(AnimateHatchExit(cellIdx, role, k));
        }

        IEnumerator AnimateHatchExit(int cellIdx, BeeRole role, int idx)
        {
            Vector2 start = BeeKingDefs.TierCellWorldPos(ActiveTier, cellIdx);
            Vector2 end = start + new Vector2(idx == 0 ? -1.1f : 1.1f, -1.0f);
            var t = registry.InstantiateCombatBee(role, worldRoot, Vector3.zero, 0.56f, Quaternion.identity);
            for (float el = 0f; el < 2.0f; el += Time.deltaTime)
            {
                if (!t) yield break;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(el / 2.0f));
                Vector2 p = Vector2.Lerp(start, end, u) + new Vector2(0f, 0.28f * Mathf.Sin(u * Mathf.PI));
                t.localPosition = new Vector3(p.x, p.y, -0.95f);
                t.localRotation = CutawayRotation(end - start);
                t.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, Mathf.Min(1f, u * 2.5f));
                yield return null;
            }
            if (t) BeeKingDefs.SafeDestroy(t.gameObject);
        }

        public void SyncView(BeeKingSimulation sim, bool isActiveView, bool reducedMotion)
        {
            worldRoot.gameObject.SetActive(isActiveView);
            VisibleBattleUnits.Clear();
            ActiveHiveBattle = null;
            if (!isActiveView || sim == null) return;

            var col = sim.GetColony(ActiveColonyId) ?? sim.MotherColony;
            if (col == null) return;
            ActiveColonyId = col.colonyId;
            cachedUnlockedTiers = col.MaxUnlockedTier;
            if (ActiveTier > cachedUnlockedTiers) ActiveTier = cachedUnlockedTiers;
            if (cachedUnlockedTiers <= 1) OverviewAllTiers = false;

            // Sync Both Unified 19-Cell Tiers (Tầng 1 & Tầng 2)
            for (int tier = 1; tier <= BeeKingDefs.MaxHiveTiers; tier++)
            {
                int ti = tier - 1;
                bool tierUnlocked = tier <= cachedUnlockedTiers;
                if (tierGroups[ti]) tierGroups[ti].gameObject.SetActive(tierUnlocked);
                if (tier >= 2 && tierShafts[tier - 2]) tierShafts[tier - 2].SetActive(tierUnlocked);
                if (!tierUnlocked) continue;

                var arr = col.GetCellsForTier(tier);
                int openMax = col.GetCellCountForTier(tier);
                for (int i = 0; i < 19; i++)
                {
                    bool open = i < openMax;
                    tierSlots[ti][i].gameObject.SetActive(open);
                    if (!open) continue;
                    var cell = arr[i];
                    SyncCellVisual(cell, tierSlots[ti][i], tierRoomVisuals[ti], prevRoomStamp[ti], i);

                    int stage = -1;
                    if (cell.queue.Count > 0 && (cell.room == RoomType.BroodChamber || cell.room == RoomType.YoungQueenChamber))
                        stage = Mathf.Min(3, Mathf.FloorToInt((1f - cell.queue[0].timeLeft / Mathf.Max(0.1f, cell.queue[0].totalDuration)) * 4f));
                    if (prevBroodStage[ti][i] != stage)
                    {
                        prevBroodStage[ti][i] = stage;
                        if (tierBroodVisuals[ti][i]) BeeKingDefs.SafeDestroy(tierBroodVisuals[ti][i]);
                        if (stage >= 0 && registry.broodStagePrefabs[stage])
                        {
                            var holder = new GameObject($"Brood_{stage}");
                            holder.transform.SetParent(tierSlots[ti][i], false);
                            int qty = (cell.queue[0].order == OrderType.Scout || cell.queue[0].order == OrderType.YoungQueen || cell.queue[0].order == OrderType.ArmorTank || cell.queue[0].order == OrderType.PollenMage) ? 1 : 2;
                            for (int k = 0; k < qty; k++)
                            {
                                var m = Instantiate(registry.broodStagePrefabs[stage], holder.transform, false);
                                m.transform.localPosition = new Vector3(qty == 1 ? 0f : (k == 0 ? -0.25f : 0.25f), -0.04f, -0.60f);
                                m.transform.localScale = Vector3.one * 0.72f;
                            }
                            tierBroodVisuals[ti][i] = holder;
                        }
                    }

                    if (prevBorerFlag[ti][i] != cell.hasWaxBorer)
                    {
                        prevBorerFlag[ti][i] = cell.hasWaxBorer;
                        if (tierBorerVisuals[ti][i]) BeeKingDefs.SafeDestroy(tierBorerVisuals[ti][i]);
                        if (cell.hasWaxBorer)
                        {
                            var pf = registry.waxBorerPrefab ? registry.waxBorerPrefab : registry.enemyPrefabs[3];
                            var h = BeeKingAssetRegistry.InstantiateNormalized(pf, tierSlots[ti][i], new Vector3(0.25f, 0.1f, -0.75f), 0.60f, Quaternion.identity);
                            if (h) { h.localRotation = CutawayRotation(new Vector2(0.8f, 0.5f)); tierBorerVisuals[ti][i] = h.gameObject; }
                        }
                    }
                }
            }

            // Pending larvae cocoons follow the ACTUAL QueenChamber location (even if moved to Tier 2 or Tier 3!)
            col.TryFindRoomLocation(RoomType.QueenChamber, out int qTier, out int qCell);
            int visCocoons = Mathf.Min(6, col.pendingLarvae);
            int larvaStamp = visCocoons * 1000 + qTier * 100 + qCell;
            if (larvaStamp != prevLarvaVisualStamp)
            {
                prevLarvaVisualStamp = larvaStamp;
                foreach (var g in pendingLarvaCocoons) BeeKingDefs.SafeDestroy(g);
                pendingLarvaCocoons.Clear();
                if (registry.broodStagePrefabs[1])
                {
                    Transform qSlot = tierSlots[Mathf.Clamp(qTier - 1, 0, BeeKingDefs.MaxHiveTiers - 1)][Mathf.Clamp(qCell, 0, 18)];
                    for (int k = 0; k < visCocoons; k++)
                    {
                        float a = k * Mathf.PI / 3f;
                        var m = Instantiate(registry.broodStagePrefabs[1], qSlot, false);
                        m.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.42f, -0.65f);
                        m.transform.localScale = Vector3.one * 0.46f;
                        pendingLarvaCocoons.Add(m);
                    }
                }
            }

            // Check live Inside-Hive battle BEFORE rendering BeeQuarters so defending bees LEAVE their cells (ZERO duplicate bees!)
            var hiveBat = sim.ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == col.colonyId);
            ActiveHiveBattle = hiveBat;

            // REAL-COUNT Resident Roster (ZERO phantom/duplicate bees — bees fighting in hiveBat vacate their Quarters cells!)
            int realNectarForagers = sim.BusyForageWorkers(col.colonyId, ResourceType.Nectar);
            int realPollenForagers = sim.BusyForageWorkers(col.colonyId, ResourceType.Pollen);
            int fightingW = 0, fightingS = 0, fightingG = 0, fightingV = 0, fightingT = 0, fightingA = 0, fightingM = 0;
            if (hiveBat != null)
            {
                foreach (var u in hiveBat.units)
                {
                    if (!u.isPlayer || u.isStructure || u.isDying || u.hp <= 0) continue;
                    switch (u.beeRole)
                    {
                        case BeeRole.Worker: fightingW++; break;
                        case BeeRole.Scout: fightingS++; break;
                        case BeeRole.Guard: fightingG++; break;
                        case BeeRole.VenomSpitter: fightingV++; break;
                        case BeeRole.ArmorTank: fightingT++; break;
                        case BeeRole.WindAssassin: fightingA++; break;
                        case BeeRole.PollenMage: fightingM++; break;
                    }
                }
            }
            int freeW = sim.FreeWorkers(col);
            int freeS = Mathf.Max(0, sim.FreeScouts(col) - fightingS);
            int freeG = sim.FreeGuards(col);
            int freeV = sim.FreeVenomSpitters(col);
            int freeT = sim.FreeArmorTanks(col);
            int freeA = sim.FreeWindAssassins(col);
            int freeM = sim.FreePollenMages(col);
            int fightStamp = hiveBat != null ? (1 + fightingW + fightingG * 3 + fightingV * 5 + fightingT * 7 + fightingA * 11 + fightingM * 13) : 0;

            int rosterStamp = qTier * 1000000 + qCell * 50000 + freeW * 2000 + freeS * 400 + freeG * 80 + freeV * 17 + freeT * 7 + freeA * 3 + freeM * 11 + col.TotalWounded * 29 + fightStamp * 37;
            foreach (var c in col.EnumerateAllCells()) if (c.room == RoomType.BeeQuarters && c.IsReady) rosterStamp += ((int)c.assignedCaste + 1) * (c.index + 3) * 19;
            if (rosterStamp != prevRosterStamp)
            {
                prevRosterStamp = rosterStamp;
                foreach (var t in residentBees) if (t) BeeKingDefs.SafeDestroy(t.gameObject);
                foreach (var r in healingRings) if (r) BeeKingDefs.SafeDestroy(r);
                residentBees.Clear(); residentRoles.Clear(); residentHomes.Clear(); healingRings.Clear();

                // Queen resides in her ACTUAL QueenChamber cell!
                SpawnResidentAt(BeeRole.YoungQueen, 1, 0.88f, BeeKingDefs.TierCellWorldPos(qTier, qCell));

                var roleRemaining = new Dictionary<BeeRole, int>
                {
                    { BeeRole.Worker, freeW },
                    { BeeRole.Scout, freeS },
                    { BeeRole.Guard, freeG },
                    { BeeRole.VenomSpitter, freeV },
                    { BeeRole.ArmorTank, freeT },
                    { BeeRole.WindAssassin, freeA },
                    { BeeRole.PollenMage, freeM }
                };

                for (int t = 1; t <= cachedUnlockedTiers; t++)
                {
                    var arr = col.GetCellsForTier(t);
                    int maxC = col.GetCellCountForTier(t);
                    if (arr == null) continue;
                    for (int ci = 0; ci < maxC; ci++)
                    {
                        var cell = arr[ci];
                        if (cell == null || !cell.IsReady) continue;
                        Vector2 cPos = BeeKingDefs.TierCellWorldPos(t, ci);
                        if (cell.room == RoomType.BeeQuarters)
                        {
                            int cap = BeeKingDefs.GetQuartersCapacity(cell.assignedCaste, cell.roomLevel);
                            int avail = roleRemaining.TryGetValue(cell.assignedCaste, out int rAvail) ? rAvail : 0;
                            int showCount = Mathf.Min(cap, avail);
                            roleRemaining[cell.assignedCaste] = Mathf.Max(0, avail - showCount);
                            float w = cell.assignedCaste == BeeRole.ArmorTank ? 0.54f : cell.assignedCaste == BeeRole.Guard ? 0.50f : cell.assignedCaste == BeeRole.VenomSpitter || cell.assignedCaste == BeeRole.PollenMage ? 0.46f : 0.40f;
                            SpawnResidentAt(cell.assignedCaste, showCount, w, cPos);
                        }
                        else if (cell.room == RoomType.HealingChamber)
                        {
                            var hRing = GameObject.CreatePrimitive(PrimitiveType.Quad);
                            BeeKingDefs.SafeDestroy(hRing.GetComponent<Collider>());
                            hRing.transform.SetParent(worldRoot, false);
                            hRing.transform.localPosition = new Vector3(cPos.x, cPos.y, -0.58f);
                            hRing.transform.localScale = Vector3.one * 1.48f;
                            hRing.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(registry.shieldRingTex, new Color(0.26f, 0.95f, 0.58f, 0.85f), 3095);
                            healingRings.Add(hRing);

                            if (hiveBat == null && col.woundedBees != null && col.woundedBees.Count > 0)
                            {
                                int showW = Mathf.Min(6, col.woundedBees.Count);
                                for (int wi = 0; wi < showW; wi++)
                                    SpawnResidentAt(col.woundedBees[wi].role, 1, 0.42f, cPos);
                            }
                        }
                    }
                }
            }

            // Animate ONLY the EXACT REAL count of workers currently foraging on active squads!
            SyncForagerTrafficReal(col, realNectarForagers, realPollenForagers);
            SyncInsideHiveBattleVisuals(hiveBat);

            Vector2 selPos = BeeKingDefs.TierCellWorldPos(ActiveTier, SelectedCell);
            if (selectionRing) selectionRing.transform.localPosition = new Vector3(selPos.x, selPos.y, -0.78f);

            if (questBeaconRing && questTargetTier >= 1 && questTargetCell >= 0)
            {
                questBeaconRing.SetActive(true);
                Vector2 qp = BeeKingDefs.TierCellWorldPos(questTargetTier, questTargetCell);
                float pulse = 1.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
                questBeaconRing.transform.localPosition = new Vector3(qp.x, qp.y, -0.82f);
                questBeaconRing.transform.localScale = Vector3.one * pulse;
            }
            else if (questBeaconRing) questBeaconRing.SetActive(false);

            if (!reducedMotion) AnimateResidentBees();
            UpdateCameraFraming();
        }

        void SyncCellVisual(CombCellData cell, Transform slot, GameObject[] visuals, int[] stamps, int idx)
        {
            if (cell == null || !slot) return;
            int stamp = (int)cell.room + (cell.buildLeft > 0f ? 40 : 0) + ((int)cell.assignedCaste * 200);
            if (stamps[idx] == stamp) return;
            stamps[idx] = stamp;
            if (visuals[idx]) BeeKingDefs.SafeDestroy(visuals[idx]);
            if (cell.room != RoomType.Empty)
            {
                var src = cell.buildLeft > 0f ? registry.GetRoomBuildingPrefab(cell.room) : registry.GetRoomActivePrefab(cell.room);
                if (src)
                {
                    var h = BeeKingAssetRegistry.InstantiateNormalized(src, slot, new Vector3(0f, 0f, -0.22f), 1.48f, Quaternion.Euler(-90f, 0f, 0f));
                    if (h) visuals[idx] = h.gameObject;
                }
            }
        }

        void SyncInsideHiveBattleVisuals(SwarmBattle bat)
        {
            var seenU = new HashSet<string>();
            if (bat != null)
            {
                foreach (var u in bat.units)
                {
                    seenU.Add(u.unitId);
                    if (!battleActors.TryGetValue(u.unitId, out var vis) || !vis)
                    {
                        if (u.isHiveCore)
                        {
                            var coreRoot = new GameObject("PlayerHiveCoreSanctuary").transform;
                            coreRoot.SetParent(worldRoot, false);
                            if (registry.playerHiveCorePrefab)
                            {
                                var crown = BeeKingAssetRegistry.InstantiateNormalized(registry.playerHiveCorePrefab, coreRoot, Vector3.zero, 1.95f, Quaternion.identity);
                                if (crown) crown.name = "RoyalBeeswaxCrown";
                            }
                            vis = coreRoot;
                        }
                        else
                        {
                            vis = u.isPlayer
                                ? registry.InstantiateCombatBee(u.beeRole, worldRoot, Vector3.zero, u.beeRole == BeeRole.ArmorTank ? 0.80f : u.beeRole == BeeRole.Guard ? 0.72f : 0.66f, Quaternion.identity)
                                : BeeKingAssetRegistry.InstantiateNormalized(registry.GetThreatPrefab(u.enemyType), worldRoot, Vector3.zero, 0.92f, Quaternion.identity);
                        }
                        battleActors[u.unitId] = vis;
                    }
                    if (vis)
                    {
                        if (u.isHiveCore)
                        {
                            float pulse = 1.02f + 0.05f * Mathf.Sin(Time.time * 4.5f);
                            vis.localPosition = new Vector3(u.pos.x, u.pos.y, -0.78f);
                            vis.localRotation = Quaternion.identity;
                            vis.localScale = Vector3.one * pulse;
                            if (!u.isDying)
                                VisibleBattleUnits.Add(new VisibleCombatUnitInfo { worldHeadPos = vis.position + new Vector3(0f, 1.08f, 0f), unit = u });
                            continue;
                        }
                        float deathTilt = u.isDying ? u.deathProgress * 180f : 0f;
                        float dropY = u.isDying ? u.deathProgress * 0.42f : 0f;
                        float scale = u.isDying ? Mathf.Lerp(1f, 0.28f, u.deathProgress) : 1f;
                        float wingBob = u.isPlayer && !u.isDying ? 0.05f * Mathf.Sin(Time.time * 9f + u.slotIndex) : 0f;
                        vis.localPosition = new Vector3(u.pos.x, u.pos.y - dropY + wingBob, -0.94f);
                        // EXACT nose-forward cutaway rotation!
                        vis.localRotation = CutawayRotation(u.facing, 0f, deathTilt);
                        vis.localScale = Vector3.one * scale;

                        var anim = vis.GetComponentInChildren<Animator>();
                        if (anim && u.isPlayer)
                            BeeKingAssetRegistry.TryCrossFade(anim, u.attackAnimLeft > 0f ? "Escort" : u.beeRole == BeeRole.Guard || u.beeRole == BeeRole.ArmorTank ? "Guard_Stance" : "Cruise", 0.08f);
                        var motion = vis.GetComponentInChildren<FlowerKingdom.InsectMotion>();
                        if (motion)
                            motion.SetMode(u.hitFlashLeft > 0f ? FlowerKingdom.InsectMotion.Mode.Hit : u.attackAnimLeft > 0f ? FlowerKingdom.InsectMotion.Mode.Attack : FlowerKingdom.InsectMotion.Mode.Walk);

                        if (!u.isPlayer && u.carryingLarva && !carriedLarvaVisuals.ContainsKey(u.unitId) && registry.broodStagePrefabs[1])
                        {
                            var cl = Instantiate(registry.broodStagePrefabs[1], vis, false);
                            cl.transform.localPosition = new Vector3(0f, 0.15f, 0.35f);
                            cl.transform.localScale = Vector3.one * 0.45f;
                            carriedLarvaVisuals[u.unitId] = cl;
                        }
                        else if (!u.carryingLarva && carriedLarvaVisuals.TryGetValue(u.unitId, out var oldCl))
                        {
                            BeeKingDefs.SafeDestroy(oldCl);
                            carriedLarvaVisuals.Remove(u.unitId);
                        }
                        if (!u.isDying)
                            VisibleBattleUnits.Add(new VisibleCombatUnitInfo { worldHeadPos = vis.position + new Vector3(0f, 0.72f, 0f), unit = u });
                    }
                }
            }
            foreach (var k in new List<string>(battleActors.Keys))
                if (!seenU.Contains(k)) { if (battleActors[k]) BeeKingDefs.SafeDestroy(battleActors[k].gameObject); battleActors.Remove(k); }

            var seenP = new HashSet<string>();
            if (bat != null)
            {
                foreach (var pj in bat.projectiles)
                {
                    seenP.Add(pj.projId);
                    if (!activeProjectiles.TryGetValue(pj.projId, out var pVis) || !pVis)
                    {
                        var holder = new GameObject("HiveProjectile");
                        holder.transform.SetParent(worldRoot, false);
                        Color col = pj.isPollenHeal ? new Color(1f, 0.88f, 0.25f, 1f) : pj.isEnemyAcid ? new Color(0.95f, 0.30f, 0.18f, 1f) : new Color(0.24f, 0.98f, 0.44f, 1f);
                        if (pj.isPollenHeal) BeeKingAssetRegistry.CreatePollenBombObject(holder.transform, col, 1.05f);
                        else if (pj.isVenom || pj.isEnemyAcid) BeeKingAssetRegistry.CreateVenomDropletObject(holder.transform, col, 0.88f);
                        else BeeKingAssetRegistry.CreateVenomNeedleObject(holder.transform, col, 1.0f);
                        pVis = holder.transform;
                        activeProjectiles[pj.projId] = pVis;
                    }
                    Vector2 p = Vector2.Lerp(pj.startPos, pj.endPos, Mathf.Clamp01(pj.progress));
                    float bombArc = pj.isPollenHeal ? Mathf.Sin(Mathf.Clamp01(pj.progress) * Mathf.PI) * 0.95f : 0f;
                    pVis.localPosition = new Vector3(p.x, p.y + bombArc, -1.04f);
                    Vector2 dir = pj.endPos - pj.startPos;
                    if (pj.isPollenHeal) pVis.localRotation = Quaternion.Euler(pj.progress * 300f, pj.progress * 220f, 0f);
                    else if (dir.sqrMagnitude > 0.001f) pVis.localRotation = CutawayRotation(dir);
                }
            }
            foreach (var k in new List<string>(activeProjectiles.Keys))
                if (!seenP.Contains(k)) { if (activeProjectiles[k]) BeeKingDefs.SafeDestroy(activeProjectiles[k].gameObject); activeProjectiles.Remove(k); }

            var seenVfx = new HashSet<string>();
            if (bat != null)
            {
                foreach (var v in bat.vfxEvents)
                {
                    if (v.kind == CombatVfxKind.VenomBeam) continue;
                    seenVfx.Add(v.vfxId);
                    if (!activeVfx.TryGetValue(v.vfxId, out var vVis) || !vVis)
                    {
                        vVis = registry.CreateVfxRingObject(worldRoot, v.kind, v.color, false);
                        activeVfx[v.vfxId] = vVis;
                    }
                    float u = Mathf.Clamp01(v.age / Mathf.Max(0.05f, v.duration));
                    vVis.localPosition = new Vector3(v.worldPos.x, v.worldPos.y, -0.88f);
                    BeeKingAssetRegistry.SyncMultiLayerVfx(vVis, v.kind, v.color, u, v.radius * 1.65f, false);
                }
            }
            foreach (var k in new List<string>(activeVfx.Keys))
                if (!seenVfx.Contains(k)) { if (activeVfx[k]) BeeKingDefs.SafeDestroy(activeVfx[k].gameObject); activeVfx.Remove(k); }
        }

        // Renders EXACTLY realNectar + realPollen foraging workers (0 phantom bees!)
        void SyncForagerTrafficReal(ColonyData col, int realNectar, int realPollen)
        {
            int want = Mathf.Clamp(realNectar + realPollen, 0, 12);
            while (foragerStreamBees.Count > want)
            {
                int last = foragerStreamBees.Count - 1;
                if (foragerStreamBees[last]) BeeKingDefs.SafeDestroy(foragerStreamBees[last].gameObject);
                foragerStreamBees.RemoveAt(last);
                foragerCargos.RemoveAt(last);
                foragerIsPollen.RemoveAt(last);
            }
            while (foragerStreamBees.Count < want)
            {
                var b = registry.InstantiateCombatBee(BeeRole.Worker, worldRoot, Vector3.zero, 0.44f, Quaternion.identity);
                var cargo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                BeeKingDefs.SafeDestroy(cargo.GetComponent<Collider>());
                cargo.transform.SetParent(b, false);
                cargo.transform.localPosition = new Vector3(0f, -0.10f, -0.06f);
                cargo.transform.localScale = Vector3.one * 0.14f;
                cargo.GetComponent<Renderer>().sharedMaterial = BeeKingAssetRegistry.CreateTransparentUnlitMaterial(null, new Color(1f, 0.65f, 0.10f, 1f), 3140);
                foragerStreamBees.Add(b);
                foragerCargos.Add(cargo);
                foragerIsPollen.Add(false);
            }

            if (want == 0) return;
            Vector2 storagePos = col.TryFindRoomLocation(RoomType.HoneyPollenStorage, out int stTier, out int stCell)
                ? BeeKingDefs.TierCellWorldPos(stTier, stCell)
                : BeeKingDefs.HexWorldPos(1);
            Vector2 entrancePos = new Vector2(-4.55f, -3.35f);
            Vector2 outsidePos = new Vector2(-6.5f, -4.3f);
            float baseT = BeeKingDefs.VisualTime * 0.30f;

            for (int i = 0; i < foragerStreamBees.Count; i++)
            {
                var bee = foragerStreamBees[i];
                if (!bee) continue;
                bool isPol = i >= realNectar;
                if (foragerIsPollen[i] != isPol && foragerCargos[i])
                {
                    foragerIsPollen[i] = isPol;
                    foragerCargos[i].GetComponent<Renderer>().sharedMaterial.color = isPol ? new Color(1f, 0.90f, 0.22f, 1f) : new Color(1f, 0.62f, 0.10f, 1f);
                }

                float phase = (baseT + i / (float)Mathf.Max(1, foragerStreamBees.Count)) % 1f;
                bool returning = phase >= 0.5f;
                if (foragerCargos[i]) foragerCargos[i].SetActive(returning);

                Vector2 pos, dir;
                if (!returning)
                {
                    float u = phase * 2f;
                    if (u < 0.65f) { float k = u / 0.65f; pos = Vector2.Lerp(storagePos, entrancePos, k); dir = entrancePos - storagePos; }
                    else { float k = (u - 0.65f) / 0.35f; pos = Vector2.Lerp(entrancePos, outsidePos, k); dir = outsidePos - entrancePos; }
                }
                else
                {
                    float u = (phase - 0.5f) * 2f;
                    if (u < 0.35f) { float k = u / 0.35f; pos = Vector2.Lerp(outsidePos, entrancePos, k); dir = entrancePos - outsidePos; }
                    else { float k = (u - 0.35f) / 0.65f; pos = Vector2.Lerp(entrancePos, storagePos, k); dir = storagePos - entrancePos; }
                }

                float arcY = Mathf.Sin(phase * Mathf.PI * 2f) * 0.22f;
                bee.localPosition = new Vector3(pos.x, pos.y + arcY, -0.96f);
                bee.localRotation = CutawayRotation(dir);
            }
        }

        void SpawnResidentAt(BeeRole role, int count, float width, Vector2 homePos)
        {
            for (int i = 0; i < count; i++)
            {
                var h = registry.InstantiateCombatBee(role, worldRoot, Vector3.zero, width, Quaternion.identity);
                if (h)
                {
                    var anim = h.GetComponentInChildren<Animator>();
                    if (anim)
                    {
                        string clip = role == BeeRole.YoungQueen ? "Hive_Idle"
                            : role == BeeRole.Guard || role == BeeRole.ArmorTank ? "Guard_Stance"
                            : role == BeeRole.Scout || role == BeeRole.VenomSpitter || role == BeeRole.WindAssassin ? "Cruise"
                            : "Hover";
                        BeeKingAssetRegistry.TryCrossFade(anim, clip, 0.1f);
                    }
                    residentBees.Add(h); residentRoles.Add(role); residentHomes.Add(homePos);
                }
            }
        }

        void AnimateResidentBees()
        {
            float t = BeeKingDefs.VisualTime;
            for (int i = 0; i < residentBees.Count; i++)
            {
                var bee = residentBees[i];
                if (!bee) continue;
                BeeRole role = residentRoles[i];
                Vector2 home = i < residentHomes.Count ? residentHomes[i] : Vector2.zero;
                float speed = role == BeeRole.Guard || role == BeeRole.WindAssassin ? 0.75f : 0.45f;
                float ang = i * 1.15f + t * speed;
                if (role == BeeRole.YoungQueen)
                {
                    Vector2 p = home + new Vector2(0.06f * Mathf.Sin(ang), 0.07f * Mathf.Cos(ang));
                    bee.localPosition = new Vector3(p.x, p.y, -0.86f);
                    bee.localRotation = CutawayRotation(new Vector2(0.85f, -0.35f + 0.12f * Mathf.Sin(ang)));
                }
                else
                {
                    float rX = 0.34f, rY = 0.28f;
                    Vector2 p = home + new Vector2(rX * Mathf.Cos(ang), rY * Mathf.Sin(ang));
                    Vector2 tangent = new Vector2(-rX * Mathf.Sin(ang), rY * Mathf.Cos(ang));
                    bee.localPosition = new Vector3(p.x, p.y, -0.84f);
                    // Orbit smoothly nose-forward along the ellipse tangent!
                    bee.localRotation = CutawayRotation(tangent);
                }
            }
        }

        void UpdateCameraFraming()
        {
            if (!hiveCamera) return;
            float rtW = hiveCamera.targetTexture ? hiveCamera.targetTexture.width : Screen.width;
            float rtH = hiveCamera.targetTexture ? hiveCamera.targetTexture.height : Screen.height;
            hiveCamera.rect = new Rect(0f, 0f, 1f, 1f);
            float aspect = Mathf.Max(0.5f, rtW / Mathf.Max(1f, rtH));
            hiveCamera.aspect = aspect;

            float spacing = BeeKingDefs.TierVerticalSpacing;
            float ovY = cachedUnlockedTiers <= 1 ? 0f : -spacing * 0.5f;
            float ovHalfH = cachedUnlockedTiers <= 1 ? 5.6f : 12.8f;
            float ovHalfW = cachedUnlockedTiers <= 1 ? 6.8f : 9.2f;

            // Continuously track the live Inside-Hive battle clash unless the player manually panned away!
            if (ActiveHiveBattle != null && !ActiveHiveBattle.isFinished)
            {
                if (trackedBattleId != ActiveHiveBattle.battleId)
                {
                    trackedBattleId = ActiveHiveBattle.battleId;
                    battleCameraManualPan = false;
                }
                if (!battleCameraManualPan && ActiveTier == 1 && !OverviewAllTiers && !ZoomedCell)
                {
                    Vector2 clash = ActiveHiveBattle.GetCombatFocusPos();
                    Vector2 desiredPan = new Vector2(Mathf.Clamp(clash.x, -3.2f, 3.2f), Mathf.Clamp(clash.y, -2.8f, 2.8f));
                    PanOffset = Application.isPlaying
                        ? Vector2.Lerp(PanOffset, desiredPan, Mathf.Min(1f, Time.deltaTime * 4.5f))
                        : desiredPan;
                }
            }
            else if (!string.IsNullOrEmpty(trackedBattleId))
            {
                trackedBattleId = "";
                battleCameraManualPan = false;
            }

            bool focusingBattle = ActiveHiveBattle != null && !ActiveHiveBattle.isFinished && !battleCameraManualPan && ActiveTier == 1 && !OverviewAllTiers && !ZoomedCell;
            Vector2 center = OverviewAllTiers ? new Vector2(0f, ovY) :
                             ZoomedCell ? BeeKingDefs.TierCellWorldPos(ActiveTier, SelectedCell) :
                             new Vector2(PanOffset.x, -(ActiveTier - 1) * spacing + PanOffset.y);
            float halfH = OverviewAllTiers ? ovHalfH : (ZoomedCell ? 2.4f : (focusingBattle ? 4.45f : 5.6f));
            float halfW = OverviewAllTiers ? ovHalfW : (ZoomedCell ? 3.2f : (focusingBattle ? 5.60f : 6.9f));
            float ortho = Mathf.Max(halfH, halfW / aspect);
            hiveCamera.orthographic = true;
            hiveCamera.orthographicSize = ortho;
            hiveCamera.transform.rotation = Quaternion.identity;

            float rightDrawerShift = 0.055f * ortho * aspect;
            Vector3 basePos = worldRoot ? worldRoot.position : transform.position;
            hiveCamera.transform.position = new Vector3(basePos.x + center.x + rightDrawerShift, basePos.y + center.y - 0.03f * ortho, basePos.z - 16f);
        }

        public void RenderPiPFeed(RenderTexture pipRt, Vector2 focusXY)
        {
            if (!hiveCamera || !pipRt) return;
            var prevRt = hiveCamera.targetTexture;
            bool prevEn = hiveCamera.enabled;
            var prevPos = hiveCamera.transform.position;
            float prevOrtho = hiveCamera.orthographicSize;
            float prevAspect = hiveCamera.aspect;

            hiveCamera.targetTexture = pipRt;
            hiveCamera.rect = new Rect(0f, 0f, 1f, 1f);
            hiveCamera.aspect = Mathf.Max(0.5f, pipRt.width / (float)Mathf.Max(1, pipRt.height));
            hiveCamera.orthographic = true;
            hiveCamera.orthographicSize = 3.55f;
            hiveCamera.transform.rotation = Quaternion.identity;
            Vector3 basePos = worldRoot ? worldRoot.position : transform.position;
            hiveCamera.transform.position = new Vector3(basePos.x + Mathf.Clamp(focusXY.x, -3.4f, 3.4f), basePos.y + Mathf.Clamp(focusXY.y, -3.0f, 3.0f), basePos.z - 16f);
            hiveCamera.enabled = true;
            hiveCamera.Render();

            hiveCamera.targetTexture = prevRt;
            hiveCamera.aspect = prevAspect;
            hiveCamera.transform.position = prevPos;
            hiveCamera.orthographicSize = prevOrtho;
            hiveCamera.enabled = prevEn;
        }

        public Vector3 GetCellWorldPosition(int idx, int tier = -1)
        {
            int useTier = Mathf.Clamp(tier < 0 ? ActiveTier : tier, 1, BeeKingDefs.MaxHiveTiers);
            return tierSlots[useTier - 1][Mathf.Clamp(idx, 0, 18)].position;
        }
    }
}
