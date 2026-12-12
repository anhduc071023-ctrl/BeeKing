using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BeeKing.Data;

namespace BeeKing.Simulation
{
    public sealed class BeeKingSimulation
    {
        public KingdomSaveData State { get; private set; }
        public SwarmCombatEngine Combat { get; } = new SwarmCombatEngine();
        public List<SwarmBattle> ActiveBattles => Combat.ActiveBattles;
        public bool PauseEnemyAttackTimers { get; set; }

        public event Action<string> OnAudioEvent;
        public event Action<string> OnNotice;
        public event Action<NodeId, int, OrderType> OnUnitHatched;
        public event Action<SwarmBattle> OnBattleStarted;
        public event Action<SwarmBattle> OnBattleResolved;
        public event Action<BeeRole> OnNewSpeciesUnlocked;
        public event Action<NodeId> OnNodePurified;
        public event Action OnEndlessGameOver;
        public event Action OnStateChanged;

        int nextIdCounter = 1;
        float combatTickAccum;
        float hiveRepairAccum;
        float depletedWarnCooldown;
        float saveTimer;
        public bool AutoSaveEnabled { get; set; } = true;

        public BeeKingSimulation(KingdomSaveData initial = null)
        {
            State = initial ?? CreateNewKingdom(GameMode.Campaign);
            if (State.colonies != null)
            {
                foreach (var c in State.colonies)
                    if (c != null && c.unlockedTiers > BeeKingDefs.MaxHiveTiers) c.unlockedTiers = BeeKingDefs.MaxHiveTiers;
            }
            Combat.OnAudioEvent += id => OnAudioEvent?.Invoke(id);
            Combat.OnBattleEnded += HandleSwarmBattleEnded;
            RefreshFogOfWar();
        }

        string NewId(string prefix) => $"{prefix}_{nextIdCounter++}_{Mathf.RoundToInt(State.playTimeSeconds * 100f)}";

        public static KingdomSaveData CreateNewKingdom(GameMode mode)
        {
            bool isSandbox = BeeKingDefs.IsSandboxMode(mode);
            var data = new KingdomSaveData
            {
                mode = mode,
                chapter = 1,
                mapLayoutSeed = UnityEngine.Random.Range(10000, 999999)
            };

            var mother = CreateColony(NodeId.MotherHive, "Hốc Nhãn Mẹ", true);
            if (mode == GameMode.SandboxDeveloped)
            {
                data.chapter = 4;
                data.adaptationMarks = 6;
                data.tutorialCompleted = true;
                mother.queenLevel = 2;
                mother.unlockedTiers = 2;
                mother.nectar = 48; mother.pollen = 28; mother.wax = 20;
                mother.workers = 6; mother.scouts = 3; mother.guards = 6; mother.venomSpitters = 5;
                mother.armorTanks = 2; mother.windAssassins = 3; mother.pollenMages = 2; mother.youngQueens = 1;
                mother.pendingLarvae = 2;
                mother.autoForageEnabled = true;
                mother.autoNectarWorkers = 3;
                mother.autoPollenWorkers = 2;
                mother.cells[8].room = RoomType.DanceFloor;
                mother.cells[9].room = RoomType.GuardStation;
                mother.cells[10].room = RoomType.MutationInstitute;
                mother.cells[11].room = RoomType.YoungQueenChamber;
                mother.cells[12].room = RoomType.HealingChamber;
                mother.tier2Cells[0].room = RoomType.BeeQuarters; mother.tier2Cells[0].assignedCaste = BeeRole.ArmorTank;
                mother.tier2Cells[1].room = RoomType.BeeQuarters; mother.tier2Cells[1].assignedCaste = BeeRole.WindAssassin;
                mother.tier2Cells[2].room = RoomType.BeeQuarters; mother.tier2Cells[2].assignedCaste = BeeRole.PollenMage;
                data.unlockedSpecialists.AddRange(new[] { SpecialistId.Lua, SpecialistId.HoPhach, SpecialistId.Mam });
                data.unlockedMutations.AddRange(new[] { MutationId.LargePollenBasket, MutationId.WindWings, MutationId.WaxArmor });
            }
            else if (mode == GameMode.SandboxFounder)
            {
                // Sa Bàn Khởi Nguyên: Huge 19-node open-world map with multiple powerful Bosses across all 4 quadrants!
                data.chapter = 4;
                data.adaptationMarks = 3;
                data.tutorialCompleted = true;
                mother.queenLevel = 2;
                mother.scouts = 2;
                mother.venomSpitters = 3;
                data.unlockedSpecialists.Add(SpecialistId.Lua);
            }
            else if (mode == GameMode.EndlessSurvival)
            {
                // Sinh Tồn Vô Tận (Wave Defense): 2-Tier Mother Hive + Young Queen ready to split off sister colonies & mutually reinforce!
                data.chapter = 3;
                data.adaptationMarks = 2;
                data.tutorialCompleted = true;
                data.endlessWave = 0;
                data.endlessWaveCountdown = 15f;
                data.endlessWaveActive = false;
                data.endlessGameOver = false;
                data.endlessTurn1BlessingOffered = false;
                data.activeWaveHazard = WaveHazardType.None;
                data.nextWaveHazard = WaveHazardType.None;
                mother.nameVi = "Thành Trì Sinh Tồn";
                mother.queenLevel = 2;
                mother.unlockedTiers = 2;
                mother.tier2Level = 1;
                mother.nectar = 44; mother.pollen = 28; mother.wax = 20;
                mother.workers = 5; mother.scouts = 2; mother.guards = 5; mother.venomSpitters = 3;
                mother.armorTanks = 1; mother.youngQueens = 1;
                mother.pendingLarvae = 3;
                mother.autoForageEnabled = true;
                mother.autoNectarWorkers = 3;
                mother.autoPollenWorkers = 2;
                mother.cells[8].room = RoomType.GuardStation;
                mother.cells[9].room = RoomType.MutationInstitute;
                mother.cells[10].room = RoomType.YoungQueenChamber;
                mother.cells[11].room = RoomType.HealingChamber;
                mother.tier2Cells[0].room = RoomType.BeeQuarters; mother.tier2Cells[0].assignedCaste = BeeRole.ArmorTank;
                data.unlockedMutations.Add(MutationId.WaxArmor);
                data.unlockedSpecialists.Add(SpecialistId.Lua);
            }
            data.colonies.Add(mother);

            bool isEndless = BeeKingDefs.IsEndlessMode(mode);
            foreach (var kv in BeeKingDefs.Nodes)
            {
                var def = kv.Value;
                if (def.sandboxOnly && !isSandbox) continue;

                bool disc = kv.Key == NodeId.MotherHive || kv.Key == NodeId.Wildflower ||
                            (isEndless && (kv.Key == NodeId.PumpkinTrellis || kv.Key == NodeId.LonganGrove || kv.Key == NodeId.CrossroadsHollow || kv.Key == NodeId.DitchHollow)) ||
                            (mode == GameMode.SandboxDeveloped && kv.Key != NodeId.SharedDepot && !def.sandboxOnly) ||
                            (mode == GameMode.SandboxFounder && (kv.Key == NodeId.SunlitOrchard || kv.Key == NodeId.PumpkinTrellis || kv.Key == NodeId.AntOutpost));
                bool endlessHollowOccupied = isEndless && (kv.Key == NodeId.CrossroadsHollow || kv.Key == NodeId.DitchHollow);
                bool shActive = endlessHollowOccupied || (!isEndless && def.hasStronghold && !(mode == GameMode.SandboxDeveloped && kv.Key == NodeId.AntOutpost));
                int shTier = endlessHollowOccupied
                    ? (kv.Key == NodeId.CrossroadsHollow ? 0 : 1)
                    : Mathf.Clamp(def.chapterRegion - 1, 0, 5);
                int shHp = endlessHollowOccupied
                    ? (kv.Key == NodeId.CrossroadsHollow ? 135 : 165)
                    : def.strongholdHp;
                bool hasBoss = isSandbox && def.hasBossGuardian;
                data.nodes.Add(new NodeRuntimeData
                {
                    id = kv.Key,
                    discovered = disc,
                    isOwned = kv.Key == NodeId.MotherHive,
                    currentNectar = def.maxNectar,
                    currentPollen = def.maxPollen,
                    isBlooming = def.type == NodeType.FlowerPatch,
                    silkActive = !isEndless && kv.Key == NodeId.CrossroadsHollow && mode != GameMode.SandboxDeveloped,
                    strongholdActive = shActive,
                    strongholdTierIndex = shActive ? shTier : 0,
                    strongholdHp = shHp,
                    strongholdMaxHp = shHp,
                    miniBossPresent = hasBoss,
                    miniBossType = hasBoss ? def.bossGuardianType : ThreatType.OrchidMantisMiniBoss,
                    nextRaidTimer = shActive ? (34f + def.chapterRegion * 12f) : 0f
                });
            }

            data.savedFormations.Add(new FormationPreset { nameVi = "Kiếm Ăn (4 Thợ + 1 Trinh sát)", workers = 4, scouts = 1 });
            data.savedFormations.Add(new FormationPreset { nameVi = "Hộ Tống (4 Thợ + 2 Vệ binh + 2 Nhổ độc)", workers = 4, guards = 2, venomSpitters = 2 });
            data.savedFormations.Add(new FormationPreset { nameVi = "Công Thành (Vệ binh + Ong Nhổ Độc)", guards = 5, venomSpitters = 4 });
            data.savedFormations.Add(new FormationPreset { nameVi = "Định Cư (4 Thợ + 2 VB + Chúa non)", workers = 4, guards = 2, includeYoungQueen = true });

            return data;
        }

        public static ColonyData CreateColony(NodeId id, string nameVi, bool isMother)
        {
            var col = new ColonyData
            {
                colonyId = id,
                nameVi = nameVi,
                isMotherHive = isMother,
                isOwned = true,
                queenLevel = 1,
                unlockedTiers = 1,
                nectar = isMother ? 18 : 0,
                pollen = isMother ? 9 : 0,
                wax = isMother ? 8 : 0,
                workers = isMother ? 4 : 0,
                scouts = isMother ? 1 : 0,
                guards = isMother ? 3 : 0,
                venomSpitters = isMother ? 2 : 0,
                pendingLarvae = isMother ? 2 : 0,
                autoNectarWorkers = 2,
                autoPollenWorkers = 1
            };
            for (int i = 0; i < 19; i++)
            {
                col.cells[i] = new CombCellData { index = i };
                col.tier2Cells[i] = new CombCellData { index = i };
                col.tier3Cells[i] = new CombCellData { index = i };
            }
            col.cells[0].room = RoomType.QueenChamber;
            col.cells[1].room = RoomType.HoneyPollenStorage;
            col.cells[2].room = RoomType.WaxWorkshop;
            col.cells[3].room = RoomType.BroodChamber;
            col.cells[4].room = RoomType.BeeQuarters; col.cells[4].assignedCaste = BeeRole.Worker;
            col.cells[5].room = RoomType.BeeQuarters; col.cells[5].assignedCaste = BeeRole.Guard;
            col.cells[6].room = RoomType.BeeQuarters; col.cells[6].assignedCaste = BeeRole.Scout;
            col.cells[7].room = RoomType.BeeQuarters; col.cells[7].assignedCaste = BeeRole.VenomSpitter;
            return col;
        }

        public ColonyData GetColony(NodeId id) => State.colonies.Find(c => c.colonyId == id && c.isOwned);
        public ColonyData MotherColony => GetColony(NodeId.MotherHive);
        public NodeRuntimeData GetNode(NodeId id) => State.nodes.Find(n => n.id == id);

        public bool IsRoleUnlocked(BeeRole role)
        {
            var st = BeeKingDefs.Roles[role];
            return st.requiredMutation == MutationId.None || State.unlockedMutations.Contains(st.requiredMutation);
        }

        int BusyLentInBattles(NodeId colonyId, BeeRole role) => ActiveBattles.Where(b => !b.isFinished).Sum(b => b.GetLentCount(colonyId, role));
        public int BusyWorkersInSquads(NodeId colonyId) => State.squads.Where(s => s.homeColony == colonyId).Sum(s => s.workers) + ActiveBattles.Where(b => !b.isFinished && b.homeColony == colonyId).Sum(b => b.initialHomeWorkers);
        public int BusyForageWorkers(NodeId colonyId, ResourceType res) => State.squads.Where(s => s.homeColony == colonyId && s.task == SquadTask.Forage && s.cargoType == res).Sum(s => s.workers);
        public int BusyScoutsInSquads(NodeId colonyId) => State.squads.Where(s => s.homeColony == colonyId).Sum(s => s.scouts);
        public int BusyGuardsInSquads(NodeId colonyId) => State.squads.Where(s => s.homeColony == colonyId).Sum(s => s.guards) + ActiveBattles.Where(b => !b.isFinished && b.homeColony == colonyId).Sum(b => b.initialHomeGuards + b.reinforcedGuards) + BusyLentInBattles(colonyId, BeeRole.Guard);
        public int BusySpittersInSquads(NodeId colonyId) => State.squads.Where(s => s.homeColony == colonyId).Sum(s => s.venomSpitters) + ActiveBattles.Where(b => !b.isFinished && b.homeColony == colonyId).Sum(b => b.initialHomeSpitters + b.reinforcedSpitters) + BusyLentInBattles(colonyId, BeeRole.VenomSpitter);
        public int BusyTanksInSquads(NodeId colonyId) => State.squads.Where(s => s.homeColony == colonyId).Sum(s => s.armorTanks) + ActiveBattles.Where(b => !b.isFinished && b.homeColony == colonyId).Sum(b => b.initialHomeTanks + b.reinforcedTanks) + BusyLentInBattles(colonyId, BeeRole.ArmorTank);
        public int BusyAssassinsInSquads(NodeId colonyId) => State.squads.Where(s => s.homeColony == colonyId).Sum(s => s.windAssassins) + ActiveBattles.Where(b => !b.isFinished && b.homeColony == colonyId).Sum(b => b.initialHomeAssassins + b.reinforcedAssassins) + BusyLentInBattles(colonyId, BeeRole.WindAssassin);
        public int BusyMagesInSquads(NodeId colonyId) => State.squads.Where(s => s.homeColony == colonyId).Sum(s => s.pollenMages) + ActiveBattles.Where(b => !b.isFinished && b.homeColony == colonyId).Sum(b => b.initialHomeMages + b.reinforcedMages) + BusyLentInBattles(colonyId, BeeRole.PollenMage);
        public int BusyYoungQueensInSquads(NodeId colonyId) => State.squads.Where(s => s.homeColony == colonyId).Sum(s => s.youngQueens);

        public int CountOutsideCombatBees(NodeId colonyId)
        {
            var col = GetColony(colonyId) ?? MotherColony;
            if (col == null) return 0;
            var battleSquadIds = new HashSet<string>();
            int total = 0;
            foreach (var b in ActiveBattles)
            {
                if (b.isFinished || b.kind == BattleKind.InsideHiveDefense || b.homeColony != col.colonyId) continue;
                if (!string.IsNullOrEmpty(b.squadId)) battleSquadIds.Add(b.squadId);
                foreach (var bs in State.squads)
                    if (bs.homeColony == col.colonyId && bs.state == SquadState.InCombat && bs.currentNode == b.mapNode)
                        battleSquadIds.Add(bs.squadId);
                total += b.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0 && BeeKingDefs.Roles[u.beeRole].isCombatUnit);
            }
            foreach (var sq in State.squads)
            {
                if (sq.homeColony != col.colonyId || sq.TotalCombatCount <= 0 || battleSquadIds.Contains(sq.squadId)) continue;
                total += sq.TotalCombatCount;
            }
            return total;
        }

        public bool HasOutsideCombatForces(NodeId colonyId)
        {
            var col = GetColony(colonyId) ?? MotherColony;
            if (col == null) return false;
            return ActiveBattles.Any(b => !b.isFinished && b.kind != BattleKind.InsideHiveDefense && b.homeColony == col.colonyId) ||
                   State.squads.Any(s => s.homeColony == col.colonyId && s.TotalCombatCount > 0);
        }

        public int FreeWorkers(ColonyData col) => Mathf.Max(0, col.workers - BusyWorkersInSquads(col.colonyId) - col.CountBuildingWorkers() - col.recoveringWorkers.Count - col.CountWounded(BeeRole.Worker));
        public int FreeScouts(ColonyData col) => Mathf.Max(0, col.scouts - BusyScoutsInSquads(col.colonyId) - col.recoveringScouts.Count - col.CountWounded(BeeRole.Scout));
        public int FreeGuards(ColonyData col) => Mathf.Max(0, col.guards - BusyGuardsInSquads(col.colonyId) - col.recoveringGuards.Count - col.CountWounded(BeeRole.Guard));
        public int FreeVenomSpitters(ColonyData col) => Mathf.Max(0, col.venomSpitters - BusySpittersInSquads(col.colonyId) - col.recoveringSpitters.Count - col.CountWounded(BeeRole.VenomSpitter));
        public int FreeArmorTanks(ColonyData col) => Mathf.Max(0, col.armorTanks - BusyTanksInSquads(col.colonyId) - col.recoveringTanks.Count - col.CountWounded(BeeRole.ArmorTank));
        public int FreeWindAssassins(ColonyData col) => Mathf.Max(0, col.windAssassins - BusyAssassinsInSquads(col.colonyId) - col.recoveringAssassins.Count - col.CountWounded(BeeRole.WindAssassin));
        public int FreePollenMages(ColonyData col) => Mathf.Max(0, col.pollenMages - BusyMagesInSquads(col.colonyId) - col.recoveringMages.Count - col.CountWounded(BeeRole.PollenMage));
        public int FreeYoungQueens(ColonyData col) => Mathf.Max(0, col.youngQueens - BusyYoungQueensInSquads(col.colonyId) - col.recoveringYoungQueens.Count);

        public int FreeByRole(ColonyData col, BeeRole r) => r switch
        {
            BeeRole.Worker => FreeWorkers(col),
            BeeRole.Scout => FreeScouts(col),
            BeeRole.Guard => FreeGuards(col),
            BeeRole.VenomSpitter => FreeVenomSpitters(col),
            BeeRole.ArmorTank => FreeArmorTanks(col),
            BeeRole.WindAssassin => FreeWindAssassins(col),
            BeeRole.PollenMage => FreePollenMages(col),
            BeeRole.YoungQueen => FreeYoungQueens(col),
            _ => 0
        };

        public int FreeTotalCombatBees(ColonyData col) => FreeGuards(col) + FreeVenomSpitters(col) + FreeArmorTanks(col) + FreeWindAssassins(col) + FreePollenMages(col);

        public int ActiveSquadsFrom(NodeId colonyId) => State.squads.Count(s => s.homeColony == colonyId && s.state != SquadState.IdleAtHive);

        public bool IsSpecialistBusy(SpecialistId sp)
        {
            if (sp == SpecialistId.None) return false;
            if (sp == SpecialistId.Mam)
                return State.colonies.Any(c => c.EnumerateAllCells().Any(cell => cell.mamAssigned));
            return State.squads.Any(s => s.specialist == sp);
        }

        // Real-time flying reinforcement squad (NO instant teleport — must fly shortest path to battle!)
        SquadData DispatchFlyingReinforcementSquad(ColonyData fromCol, NodeId targetNodeId,
            int guards, int venomSpitters, int armorTanks, int windAssassins, int pollenMages,
            bool isLentDefenseAid, string squadName, out float etaSec)
        {
            etaSec = 0f;
            if (fromCol == null) return null;
            var path = FindRoute(fromCol.colonyId, targetNodeId, false, false, out float totalDist);
            if (path == null || path.Count < 2) path = new List<NodeId> { fromCol.colonyId, targetNodeId };
            var sq = new SquadData
            {
                squadId = NewId("sq"),
                nameVi = squadName,
                homeColony = fromCol.colonyId,
                currentNode = fromCol.colonyId,
                targetNode = targetNodeId,
                routePath = path,
                routeIndex = 0,
                segmentProgress = 0f,
                segmentDistance = EdgeDistance(path[0], path[1], false, false),
                state = SquadState.MovingToTarget,
                task = SquadTask.Reinforce,
                guards = guards,
                venomSpitters = venomSpitters,
                armorTanks = armorTanks,
                windAssassins = windAssassins,
                pollenMages = pollenMages,
                guardsHp = guards * BeeKingDefs.Roles[BeeRole.Guard].maxHp,
                venomSpittersHp = venomSpitters * BeeKingDefs.Roles[BeeRole.VenomSpitter].maxHp,
                armorTanksHp = armorTanks * BeeKingDefs.Roles[BeeRole.ArmorTank].maxHp,
                windAssassinsHp = windAssassins * BeeKingDefs.Roles[BeeRole.WindAssassin].maxHp,
                pollenMagesHp = pollenMages * BeeKingDefs.Roles[BeeRole.PollenMage].maxHp,
                deliveryTransactionId = NewId("tx"),
                isLentDefenseAid = isLentDefenseAid
            };
            State.squads.Add(sq);
            etaSec = totalDist / Mathf.Max(1.0f, ComputeSquadSpeed(sq, false));
            OnAudioEvent?.Invoke("Dispatch");
            OnAudioEvent?.Invoke("Takeoff");
            OnStateChanged?.Invoke();
            return sq;
        }

        // Send Live Mid-Battle Reinforcements (flies along shortest path to the active away battle — NO instant teleport!)
        public string SendBattleReinforcements(string battleId, NodeId colonyId, BeeRole role, int requestedCount)
        {
            var b = ActiveBattles.Find(x => x.battleId == battleId && !x.isFinished);
            var col = GetColony(colonyId) ?? MotherColony;
            if (b == null || col == null) return "Không tìm thấy trận chiến đang diễn ra.";
            if (b.kind == BattleKind.InsideHiveDefense)
                return "Phòng thủ trong tổ không tự sinh thêm quân — hãy dùng nút Phòng Hộ để rút quân đang ở bên ngoài về!";
            if (!BeeKingDefs.Roles[role].isCombatUnit) return "Chỉ gửi quân chiến đấu đi tiếp viện.";
            int avail = FreeByRole(col, role);
            int send = Mathf.Min(requestedCount, avail);
            if (send <= 0) return $"Không còn {BeeKingDefs.Roles[role].nameVi} rảnh tại tổ!";
            int g = role == BeeRole.Guard ? send : 0;
            int v = role == BeeRole.VenomSpitter ? send : 0;
            int t = role == BeeRole.ArmorTank ? send : 0;
            int a = role == BeeRole.WindAssassin ? send : 0;
            int m = role == BeeRole.PollenMage ? send : 0;
            DispatchFlyingReinforcementSquad(col, b.mapNode, g, v, t, a, m, false,
                $"Tiếp Viện {BeeKingDefs.Nodes[b.mapNode].nameVi}", out float eta);
            Notify($"Đã điều +{send} {BeeKingDefs.Roles[role].nameVi} bay thẳng tiếp viện (~{Mathf.CeilToInt(eta)}s tới nơi)!");
            return null;
        }

        public string SendAllCombatReinforcements(string battleId, NodeId colonyId)
        {
            var b = ActiveBattles.Find(x => x.battleId == battleId && !x.isFinished);
            var col = GetColony(colonyId) ?? MotherColony;
            if (b == null || col == null) return "Không tìm thấy trận chiến đang diễn ra.";
            if (b.kind == BattleKind.InsideHiveDefense)
                return "Phòng thủ trong tổ không tự sinh thêm quân — hãy dùng nút Phòng Hộ để rút quân đang ở bên ngoài về!";
            int g = FreeGuards(col), v = FreeVenomSpitters(col), t = FreeArmorTanks(col), a = FreeWindAssassins(col), m = FreePollenMages(col);
            int totalSent = g + v + t + a + m;
            if (totalSent <= 0) return "Toàn bộ quân chiến đấu đã ở ngoài chiến trường!";
            DispatchFlyingReinforcementSquad(col, b.mapNode, g, v, t, a, m, false,
                $"Toàn Quân Tiếp Viện {BeeKingDefs.Nodes[b.mapNode].nameVi}", out float eta);
            Notify($"TOÀN QUÂN TIẾP VIỆN (+{totalSent} chiến binh) đang bay thẳng ra chiến trường (~{Mathf.CeilToInt(eta)}s tới nơi)!");
            return null;
        }

        // Player Caste Choice when larvae hatch from Queen / Brood Chambers
        public string HatchLarvaAs(NodeId colonyId, BeeRole chosenRole, bool hatchAll = false)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Không tìm thấy tổ.";
            if (col.pendingLarvae <= 0) return "Chưa có ấu trùng trưởng thành chờ tuyển.";
            if (chosenRole == BeeRole.YoungQueen) return "Chúa Non phải ấp riêng tại Buồng Chúa Non.";
            if (!IsRoleUnlocked(chosenRole))
            {
                var req = BeeKingDefs.Roles[chosenRole].requiredMutation;
                return $"Cần mở Đột Biến [{BeeKingDefs.Mutations[req].nameVi}] để tuyển {BeeKingDefs.Roles[chosenRole].nameVi}!";
            }

            var rStats = BeeKingDefs.Roles[chosenRole];
            int batchUnits = rStats.batchCount;
            int necCost = chosenRole == BeeRole.Worker ? 1 : chosenRole == BeeRole.Scout ? 2 : chosenRole == BeeRole.Guard ? 2 : 3;
            int polCost = chosenRole == BeeRole.Worker ? 0 : chosenRole == BeeRole.Scout ? 1 : chosenRole == BeeRole.Guard ? 2 : 3;

            int loops = hatchAll ? col.pendingLarvae : 1;
            int recruitedTotal = 0;

            for (int i = 0; i < loops; i++)
            {
                if (col.pendingLarvae <= 0) break;
                int roleCur = col.GetRoleTotalCount(chosenRole);
                int roleCap = col.GetRoleHousingCap(chosenRole);
                if (roleCur + batchUnits > roleCap)
                {
                    if (recruitedTotal == 0)
                        return $"Ô Ở của {rStats.nameVi} đã đầy ({roleCur}/{roleCap})! Xây thêm 'Ô Ở Đàn Ong' hoặc nâng cấp ô.";
                    break;
                }
                if (col.TotalPopulation + batchUnits > col.PopCap)
                {
                    if (recruitedTotal == 0) return "Đã đạt trần dân số! Nâng cấp Buồng Chúa hoặc mở Tổ Tầng 2.";
                    break;
                }
                if (col.nectar < necCost || col.pollen < polCost)
                {
                    if (recruitedTotal == 0) return $"Thiếu tài nguyên tuyển {rStats.nameVi} (cần {necCost} Mật, {polCost} Phấn).";
                    break;
                }

                col.nectar -= necCost;
                col.pollen -= polCost;
                col.pendingLarvae--;
                recruitedTotal += batchUnits;
                State.telemetry.larvaeRecruited += batchUnits;

                switch (chosenRole)
                {
                    case BeeRole.Worker: col.workers += batchUnits; OnUnitHatched?.Invoke(col.colonyId, 0, OrderType.Worker); break;
                    case BeeRole.Scout: col.scouts += batchUnits; OnUnitHatched?.Invoke(col.colonyId, 0, OrderType.Scout); break;
                    case BeeRole.Guard: col.guards += batchUnits; OnUnitHatched?.Invoke(col.colonyId, 0, OrderType.Guard); break;
                    case BeeRole.VenomSpitter: col.venomSpitters += batchUnits; OnUnitHatched?.Invoke(col.colonyId, 0, OrderType.VenomSpitter); break;
                    case BeeRole.ArmorTank: col.armorTanks += batchUnits; OnUnitHatched?.Invoke(col.colonyId, 0, OrderType.ArmorTank); break;
                    case BeeRole.WindAssassin: col.windAssassins += batchUnits; OnUnitHatched?.Invoke(col.colonyId, 0, OrderType.WindAssassin); break;
                    case BeeRole.PollenMage: col.pollenMages += batchUnits; OnUnitHatched?.Invoke(col.colonyId, 0, OrderType.PollenMage); break;
                }
            }

            // If this colony is actively fighting an Inside-Hive defense right now, freshly hatched combat bees immediately join the fight!
            if (rStats.isCombatUnit && recruitedTotal > 0)
            {
                var hiveBat = ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == col.colonyId);
                if (hiveBat != null)
                {
                    int perMax = Mathf.Max(1, Mathf.RoundToInt(rStats.maxHp * col.CombatHpMultiplier));
                    var specs = new List<SwarmCombatEngine.RecalledUnitSpec>();
                    for (int k = 0; k < recruitedTotal; k++)
                        specs.Add(new SwarmCombatEngine.RecalledUnitSpec { role = chosenRole, currentHp = perMax, maxHp = perMax });
                    Combat.AddLiveReinforcementsWithExactHp(hiveBat, col, specs);
                }
            }

            OnAudioEvent?.Invoke(rStats.isCombatUnit ? "TrainGuard" : "Hatch");
            Notify($"Đã tuyển +{recruitedTotal} {rStats.nameVi} từ lứa ấu trùng!");
            return null;
        }

        public string UnlockNextHiveTier(NodeId colonyId)
        {
            return "Mỗi tổ chỉ có 1 tầng — hãy tập trung nâng cấp chất lượng buồng và quân đội!";
        }

        public void GetTierExpandCost(int tier, int curLevel, out int nectarCost, out int pollenCost, out int waxCost)
        {
            nectarCost = 0; pollenCost = 0; waxCost = 0;
        }

        public string UpgradeHiveTierCells(NodeId colonyId, int tier)
        {
            return "Mỗi tổ chỉ có 1 tầng — nâng cấp Buồng Chúa để mở rộng thêm ô trong tổ!";
        }

        public string ActivateRoyalJellyBoost(NodeId colonyId)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Không tìm thấy tổ.";
            if (col.nectar < 10 || col.pollen < 6) return "Cần 10 Mật + 6 Phấn để tinh luyện Sữa Chúa.";
            col.nectar -= 10;
            col.pollen -= 6;
            col.royalJellyLeft = 45f;
            State.telemetry.royalJellyUsed++;
            OnAudioEvent?.Invoke("QueenUpgrade");
            Notify("Sữa Chúa Cường Hóa (45s): ấp ấu trùng nhanh 2×!");
            return null;
        }

        public void GetArmyTechUpgradeCost(int curLv, out int nectarCost, out int pollenCost, out int waxCost, out int markCost)
        {
            nectarCost = curLv switch { 0 => 10, 1 => 16, 2 => 24, 3 => 32, _ => 42 };
            pollenCost = curLv switch { 0 => 6, 1 => 10, 2 => 16, 3 => 22, _ => 28 };
            waxCost = curLv >= 3 ? (curLv == 3 ? 4 : 6) : 0;
            // Every Military Institute upgrade also requires Adaptation Marks (1 Mark for C1-C3, 2 Marks for Elite C4-C5)
            markCost = curLv >= 3 ? 2 : 1;
        }

        public void GetArmyTechUpgradeCost(int curLv, out int nectarCost, out int pollenCost, out int waxCost)
            => GetArmyTechUpgradeCost(curLv, out nectarCost, out pollenCost, out waxCost, out _);

        public string UpgradeArmyTech(NodeId colonyId, int techKind)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Không tìm thấy tổ.";
            if (col.CountReadyRooms(RoomType.GuardStation) == 0 && techKind != 0)
                return "Cần xây Viện Quân Sự trước.";

            int curLv = techKind switch
            {
                0 => col.squadCapTechLevel,
                1 => col.attackTechLevel,
                2 => col.armorTechLevel,
                3 => col.hasteTechLevel,
                4 => col.combatSupportTechLevel,
                _ => 0
            };
            int maxLv = techKind == 0 ? 3 : col.MaxMilitaryTechLevel;
            if (curLv >= 5 || (techKind == 0 && curLv >= 3)) return $"Công nghệ này đã đạt cấp tối đa (Cấp {(techKind == 0 ? 3 : 5)}).";
            if (curLv >= maxLv)
                return "Cần nâng cấp Viện Quân Sự lên Cấp 2 (hoặc xây 2 Viện) để mở khóa Tinh Nhuệ Cấp 4–5!";

            GetArmyTechUpgradeCost(curLv, out int necCost, out int polCost, out int waxCost, out int markCost);
            int reqMarks = techKind == 0 ? 0 : markCost;
            if (col.nectar < necCost || col.pollen < polCost || col.wax < waxCost || State.adaptationMarks < reqMarks)
                return $"Cần {necCost} Mật + {polCost} Phấn{(waxCost > 0 ? $" + {waxCost} Sáp" : "")}{(reqMarks > 0 ? $" + {reqMarks} Dấu Thích Nghi" : "")} (săn Boss Phụ / phá Ổ Độc để kiếm thêm Dấu).";

            col.nectar -= necCost;
            col.pollen -= polCost;
            col.wax -= waxCost;
            State.adaptationMarks -= reqMarks;
            string techName;
            switch (techKind)
            {
                case 0: col.squadCapTechLevel++; techName = $"Tổ Chức Đội Hình C{col.squadCapTechLevel}"; break;
                case 1: col.attackTechLevel++; techName = $"Kim Độc & Sát Thương C{col.attackTechLevel} (+{Mathf.RoundToInt((col.CombatAttackMultiplier - 1f) * 100f)}% ATK{(col.CombatFlatAttackBonus > 0 ? $", +{col.CombatFlatAttackBonus} ST nền" : "")})"; break;
                case 2: col.armorTechLevel++; techName = $"Giáp Chitin & Sinh Lực C{col.armorTechLevel} (+{Mathf.RoundToInt((col.CombatHpMultiplier - 1f) * 100f)}% HP, -{col.armorTechLevel * 3}% ST nhận)"; break;
                case 3: col.hasteTechLevel++; techName = $"Phản Xạ & Chí Mạng C{col.hasteTechLevel} (+{col.hasteTechLevel * 7}% Tốc đánh, +{col.hasteTechLevel * 3}% Chí mạng)"; break;
                default: col.combatSupportTechLevel++; techName = $"Dược Phẩm & Bụi Phấn C{col.combatSupportTechLevel} (Ong Phấn hồi {5 + col.CombatPollenHealBonus} HP/2.5s, +{col.CombatBleedDmgBonus} Chảy máu, hồi +{col.CombatKillSustainHeal} HP/hạ địch)"; break;
            }
            OnAudioEvent?.Invoke("MutationUnlock");
            SyncSharedMilitaryTechAcrossColonies();
            Notify($"Viện Quân Sự hoàn tất (dùng chung toàn bộ Tổ Mẹ & Tổ Con): {techName}!");
            return null;
        }

        /// <summary>
        /// Synchronizes highest Military Institute tech levels across ALL owned colonies (Mother Hive + Sub-Colonies)
        /// so upgrading military once empowers the entire empire!
        /// </summary>
        public void SyncSharedMilitaryTechAcrossColonies()
        {
            if (State?.colonies == null || State.colonies.Count == 0) return;
            int maxSq = 0, maxAtk = 0, maxArm = 0, maxHst = 0, maxSup = 0;
            foreach (var c in State.colonies)
            {
                if (c == null || !c.isOwned) continue;
                if (c.squadCapTechLevel > maxSq) maxSq = c.squadCapTechLevel;
                if (c.attackTechLevel > maxAtk) maxAtk = c.attackTechLevel;
                if (c.armorTechLevel > maxArm) maxArm = c.armorTechLevel;
                if (c.hasteTechLevel > maxHst) maxHst = c.hasteTechLevel;
                if (c.combatSupportTechLevel > maxSup) maxSup = c.combatSupportTechLevel;
            }
            foreach (var c in State.colonies)
            {
                if (c == null || !c.isOwned) continue;
                c.squadCapTechLevel = maxSq;
                c.attackTechLevel = maxAtk;
                c.armorTechLevel = maxArm;
                c.hasteTechLevel = maxHst;
                c.combatSupportTechLevel = maxSup;
            }
        }

        public string SetQuartersCaste(NodeId colonyId, int cellIdx, int tier, BeeRole newRole)
        {
            var col = GetColony(colonyId);
            var arr = col?.GetCellsForTier(tier);
            if (col == null || arr == null || cellIdx < 0 || cellIdx >= arr.Length) return "Ô không hợp lệ.";
            var cell = arr[cellIdx];
            if (cell.room != RoomType.BeeQuarters || !cell.IsReady) return "Chỉ đổi loài cho Ô Ở Đàn Ong đã xây xong.";
            if (newRole == BeeRole.YoungQueen) return "Chúa Non ở Buồng Chúa Non riêng.";
            if (!IsRoleUnlocked(newRole)) return $"Chưa mở khóa {BeeKingDefs.Roles[newRole].nameVi} qua Đột Biến!";
            if (cell.assignedCaste == newRole) return null;

            BeeRole oldRole = cell.assignedCaste;
            int freedSlots = BeeKingDefs.GetQuartersCapacity(oldRole, cell.roomLevel);
            int remainingCapOld = col.GetRoleHousingCap(oldRole) - freedSlots;
            int curOld = col.GetRoleTotalCount(oldRole);
            if (curOld > remainingCapOld)
                return $"Không thể đổi vì đang có {curOld}/{remainingCapOld} {BeeKingDefs.Roles[oldRole].nameVi} cần chỗ ở!";

            cell.assignedCaste = newRole;
            State.telemetry.quartersReassigned++;
            OnAudioEvent?.Invoke("UI_Confirm");
            Notify($"Đã phân Ô Ở cho {BeeKingDefs.Roles[newRole].nameVi} (tối đa {BeeKingDefs.GetQuartersCapacity(newRole, cell.roomLevel)} con)!");
            return null;
        }

        public string UpgradeCellRoom(NodeId colonyId, int cellIdx, int tier)
        {
            var col = GetColony(colonyId);
            var arr = col?.GetCellsForTier(tier);
            if (col == null || arr == null || cellIdx < 0 || cellIdx >= arr.Length) return "Ô không hợp lệ.";
            var cell = arr[cellIdx];
            if (!cell.IsReady) return "Phòng chưa xây xong.";
            if (cell.room != RoomType.BeeQuarters && cell.room != RoomType.HealingChamber && cell.room != RoomType.GuardStation)
                return "Chỉ nâng cấp được Ô Ở Đàn Ong, Buồng Trị Thương hoặc Viện Quân Sự.";
            if (cell.roomLevel >= 2) return "Ô này đã đạt Cấp 2 tối đa.";
            if (cell.room == RoomType.GuardStation)
            {
                if (col.wax < 6 || col.pollen < 4) return "Cần 6 Sáp + 4 Phấn để nâng Viện Quân Sự lên Cấp 2!";
                col.wax -= 6;
                col.pollen -= 4;
                cell.roomLevel = 2;
                OnAudioEvent?.Invoke("QueenUpgrade");
                Notify("Viện Quân Sự đạt Cấp 2! Mở khóa công nghệ Tinh Nhuệ C4–5 & hào quang +6% ATK/HP toàn quân!");
                return null;
            }
            if (col.wax < 4) return "Cần 4 Sáp Ong để nâng cấp thêm +2 chỗ!";

            col.wax -= 4;
            cell.roomLevel = 2;
            OnAudioEvent?.Invoke("BuildDone");
            Notify("Đã nâng cấp Ô lên Cấp 2 (+2 sức chứa)!");
            return null;
        }

        public void ClampAutoForageWorkers(ColonyData col)
        {
            if (col == null) return;
            int totalReal = Mathf.Max(0, col.workers);
            col.autoNectarWorkers = Mathf.Clamp(col.autoNectarWorkers, 0, totalReal);
            col.autoPollenWorkers = Mathf.Clamp(col.autoPollenWorkers, 0, Mathf.Max(0, totalReal - col.autoNectarWorkers));
        }

        public string SetAutoForageConfig(NodeId colonyId, bool enabled, int nectarWorkers, int pollenWorkers)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Không tìm thấy tổ.";
            if (enabled && col.CountReadyRooms(RoomType.HoneyPollenStorage) == 0)
                return "Cần có Kho Lương để Ong Thợ tự mang mật & phấn về!";

            // Enforce REAL worker budget: autoNectarWorkers + autoPollenWorkers <= col.workers (NEVER phantom bees!)
            int totalReal = Mathf.Max(0, col.workers);
            int nW = Mathf.Clamp(nectarWorkers, 0, totalReal);
            int pW = Mathf.Clamp(pollenWorkers, 0, Mathf.Max(0, totalReal - nW));
            if (enabled && nW + pW == 0 && totalReal > 0)
            {
                nW = Mathf.Max(1, (totalReal + 1) / 2);
                pW = Mathf.Max(0, totalReal - nW);
            }

            bool wasEnabled = col.autoForageEnabled;
            col.autoForageEnabled = enabled;
            col.autoNectarWorkers = nW;
            col.autoPollenWorkers = pW;
            if (enabled)
            {
                col.autoForageTimer = 1.6f;
                col.forageDepletedWaitingExplore = false;
                col.forageDepletedMsg = "";
                TryDispatchAutoForager(col, ResourceType.Nectar, col.autoNectarWorkers);
                TryDispatchAutoForager(col, ResourceType.Pollen, col.autoPollenWorkers);
            }
            OnAudioEvent?.Invoke("UI_Confirm");
            Notify(enabled
                ? $"Tự Thu BẬT: {col.autoNectarWorkers} Thợ Mật · {col.autoPollenWorkers} Thợ Phấn / {col.workers} Thợ thật!"
                : (wasEnabled ? "Đã tắt tự động thu hoạch." : $"Đã cài: {col.autoNectarWorkers} Thợ Mật · {col.autoPollenWorkers} Thợ Phấn (bấm Bật để chạy)."));
            OnStateChanged?.Invoke();
            return null;
        }

        public string InstantHealWoundedBees(NodeId colonyId)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Không tìm thấy tổ.";
            if (col.CountReadyRooms(RoomType.HealingChamber) == 0) return "Cần xây Buồng Trị Thương trước.";
            if (col.woundedBees == null || col.woundedBees.Count == 0) return "Hiện không có ong nào bị thương.";
            if (col.nectar < 3) return "Cần 3 Mật Hoa để đắp hồi phục tức thì.";
            col.nectar -= 3;
            int count = col.woundedBees.Count;
            col.woundedBees.Clear();
            OnAudioEvent?.Invoke("Recovered");
            Notify($"Đã trị thương hồi đầy máu cho {count} ong!");
            return null;
        }

        public Vector3 NodeWorldPos(NodeId id) => BeeKingDefs.GetNodeWorldPos(id, State != null ? State.chapter : 1, State != null ? State.mapLayoutSeed : 0, State != null ? State.mode : GameMode.Campaign);

        public void RefreshFogOfWar()
        {
            if (State == null || State.nodes == null) return;
            // Base colony sight radius = 8.2m (10.2m in expanded Sandbox); 1-use Scouts uncover fog permanently wherever they fly!
            State.scoutVisionRadius = BeeKingDefs.IsSandboxMode(State.mode) ? 10.2f : 8.2f;

            foreach (var n in State.nodes)
            {
                if (n.isOwned || n.id == NodeId.MotherHive) { n.discovered = true; continue; }
                if (n.discovered) continue;

                Vector3 nPos = NodeWorldPos(n.id);
                // Owned colonies base sight
                foreach (var c in State.colonies)
                {
                    if (c == null || !c.isOwned) continue;
                    Vector3 cPos = NodeWorldPos(c.colonyId);
                    if (Vector3.Distance(cPos, nPos) <= State.scoutVisionRadius)
                    {
                        n.discovered = true;
                        break;
                    }
                }
            }
        }

        public string RepairHiveCore(NodeId colonyId)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Không tìm thấy tổ.";
            if (col.hiveHp >= col.HiveMaxHp) return "Lõi Tổ đang ở trạng thái nguyên vẹn 100%!";
            if (col.wax < 3) return "Cần 3 Sáp Ong để gia cố Lõi Tổ (+60 HP).";
            col.wax -= 3;
            col.hiveHp = Mathf.Min(col.HiveMaxHp, col.hiveHp + 20);
            OnAudioEvent?.Invoke("BuildDone");
            Notify($"Đã gia cố Lõi Tổ {col.nameVi} ({col.hiveHp}/{col.HiveMaxHp} HP)!");
            return null;
        }

        public bool ClaimBattleLoot(SwarmBattle b)
        {
            if (b == null || !b.isFinished || !b.playerWon || b.lootClaimed) return false;
            b.lootClaimed = true;
            var col = GetColony(b.homeColony) ?? MotherColony;
            if (col != null)
            {
                if (b.rewardNectar > 0) col.nectar = Mathf.Min(col.NectarCap, col.nectar + b.rewardNectar);
                if (b.rewardPollen > 0) col.pollen = Mathf.Min(col.PollenCap, col.pollen + b.rewardPollen);
                if (b.rewardWax > 0) col.wax = Mathf.Min(col.WaxCap, col.wax + b.rewardWax);
            }
            if (b.rewardMarks > 0)
            {
                if (b.kind == BattleKind.TerritorySiege)
                    GrantUniqueReward($"CONQUER_{b.mapNode}", b.rewardMarks);
                else
                    State.adaptationMarks += b.rewardMarks;
            }
            OnAudioEvent?.Invoke("UI_Reward");
            Notify($"Đã thu chiến lợi phẩm: +{b.rewardNectar} Mật, +{b.rewardPollen} Phấn, +{b.rewardWax} Sáp{(b.rewardMarks > 0 ? $", +{b.rewardMarks} Dấu" : "")}!");
            return true;
        }

        public string FastForwardSquadToTarget(string squadId)
        {
            var sq = State.squads.Find(s => s.squadId == squadId);
            if (sq == null || sq.state != SquadState.MovingToTarget) return "Đội không đang bay tới mục tiêu.";
            sq.currentNode = sq.targetNode;
            sq.segmentProgress = 0f;
            if (sq.routePath != null && sq.routePath.Count > 0) sq.routeIndex = sq.routePath.Count - 1;
            if (BeginTaskAtTarget(sq)) State.squads.Remove(sq);
            OnStateChanged?.Invoke();
            return null;
        }

        List<SwarmCombatEngine.RecalledUnitSpec> ExtractSquadCombatSpecs(SquadData sq, ColonyData col)
        {
            var specs = new List<SwarmCombatEngine.RecalledUnitSpec>();
            if (sq == null || sq.TotalCombatCount <= 0) return specs;
            float hpMul = col != null ? col.CombatHpMultiplier : 1f;
            void AppendRole(BeeRole role, int count, int poolHp)
            {
                if (count <= 0) return;
                int perMax = Mathf.Max(1, Mathf.RoundToInt(BeeKingDefs.Roles[role].maxHp * hpMul));
                if (sq.unitHps != null && sq.unitHps.Count > 0)
                {
                    int added = 0;
                    foreach (var uh in sq.unitHps)
                    {
                        if (uh.role != role || uh.hp <= 0f || added >= count) continue;
                        int mHp = Mathf.Max(1, Mathf.RoundToInt(uh.maxHp > 0f ? uh.maxHp : perMax));
                        specs.Add(new SwarmCombatEngine.RecalledUnitSpec
                        {
                            role = role,
                            currentHp = Mathf.Clamp(Mathf.RoundToInt(uh.hp), 1, mHp),
                            maxHp = mHp
                        });
                        added++;
                    }
                    if (added >= count) return;
                    count -= added;
                }
                int remPool = poolHp > 0 ? poolHp : count * perMax;
                for (int i = 0; i < count; i++)
                {
                    int slotsLeft = count - i;
                    int hp = Mathf.Clamp(Mathf.RoundToInt((float)remPool / slotsLeft), 1, perMax);
                    remPool = Mathf.Max(0, remPool - hp);
                    specs.Add(new SwarmCombatEngine.RecalledUnitSpec { role = role, currentHp = hp, maxHp = perMax });
                }
            }
            AppendRole(BeeRole.ArmorTank, sq.armorTanks, sq.armorTanksHp);
            AppendRole(BeeRole.Guard, sq.guards, sq.guardsHp);
            AppendRole(BeeRole.WindAssassin, sq.windAssassins, sq.windAssassinsHp);
            AppendRole(BeeRole.VenomSpitter, sq.venomSpitters, sq.venomSpittersHp);
            AppendRole(BeeRole.PollenMage, sq.pollenMages, sq.pollenMagesHp);
            return specs;
        }

        void DepositSquadWoundedToHealing(ColonyData col, SquadData sq)
        {
            if (col == null || sq == null || sq.unitHps == null || sq.unitHps.Count == 0) return;
            if (col.woundedBees == null) col.woundedBees = new List<WoundedBeeData>();
            foreach (var uh in sq.unitHps)
            {
                if (uh.hp <= 0f || uh.hp >= uh.maxHp) continue;
                col.woundedBees.Add(new WoundedBeeData { role = uh.role, hp = uh.hp, maxHp = uh.maxHp });
            }
        }

        public string EmergencyRecallToDefendHive(NodeId colonyId)
        {
            // Target the colony actually under Inside-Hive attack if active (prevents colony-tab mismatch!)
            var hiveBat = ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == colonyId)
                       ?? ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense);
            var col = GetColony(hiveBat != null ? hiveBat.homeColony : colonyId) ?? GetColony(colonyId) ?? MotherColony;
            if (col == null) return "Không tìm thấy tổ.";

            // STRICT RULE: Button ONLY recalls combat forces currently OUTSIDE the hive — NEVER teleports, NEVER spawns new home troops & NEVER resurrects dead bees!
            if (!HasOutsideCombatForces(col.colonyId))
                return "Hiện không có đội quân chiến đấu nào đang ở bên ngoài tổ để rút về!";

            var handledSquadIds = new HashSet<string>();
            int fallenInAwayBattles = 0;

            // 1. Retreat active away battles of this colony so fallen bees are PERMANENTLY deducted
            //    and living survivors preserve EXACT remaining mid-battle HP on their squad and FLY HOME along the shortest path!
            foreach (var b in ActiveBattles.ToList())
            {
                if (b.isFinished || b.kind == BattleKind.InsideHiveDefense || b.homeColony != col.colonyId) continue;

                var battleSquads = State.squads.Where(s =>
                    s.homeColony == col.colonyId &&
                    (s.squadId == b.squadId || (s.state == SquadState.InCombat && s.currentNode == b.mapNode))).ToList();
                foreach (var bs in battleSquads) handledSquadIds.Add(bs.squadId);

                Combat.FinishRetreatImmediate(b.battleId, true);
                fallenInAwayBattles += b.totalFallen;
                // HandleSwarmBattleEnded already consolidated living survivors onto primary sq with exact unitHps and called StartReturnHome(sq)!
            }

            // 2. Turn around ANY OTHER outside combat squads of this colony (MovingToTarget, DoingTask, Snared, Retreating, etc.)
            //    so they fly straight home along the shortest path (NO instant teleport!).
            foreach (var sq in State.squads.ToList())
            {
                if (sq.homeColony != col.colonyId || sq.TotalCombatCount <= 0) continue;
                if (handledSquadIds.Contains(sq.squadId)) continue;
                if (sq.state == SquadState.ReturningHome) continue; // already flying home — keep current progress!
                if (sq.state == SquadState.Snared) sq.snareLeft = 0f;
                StartReturnHome(sq);
            }

            // Compute live flying-home count & shortest ETA
            int returningUnits = 0;
            int returningSquads = 0;
            float maxEta = 0f;
            foreach (var sq in State.squads)
            {
                if (sq.homeColony == col.colonyId && sq.TotalCombatCount > 0 && sq.state == SquadState.ReturningHome)
                {
                    returningSquads++;
                    returningUnits += sq.TotalCombatCount;
                    maxEta = Mathf.Max(maxEta, EstimateRemainingFlightSeconds(sq));
                }
            }

            OnAudioEvent?.Invoke("Recall");
            OnStateChanged?.Invoke();
            if (returningUnits > 0)
            {
                string deadNote = fallenInAwayBattles > 0 ? $" · {fallenInAwayBattles} con đã hy sinh ngoài trận!" : "";
                Notify($"TRIỆU HỒI HỘ GIÁ: {returningUnits} chiến binh ({returningSquads} đội) đang quay đầu bay thẳng về {col.nameVi} (~{Mathf.CeilToInt(maxEta)}s){deadNote}");
            }
            else if (fallenInAwayBattles > 0)
            {
                Notify($"Không còn chiến binh sống sót để rút về ({fallenInAwayBattles} ong đã hy sinh ngoài trận)!");
            }
            else
            {
                Notify("Đã chuyển góc nhìn về bảo vệ Tổ!");
            }
            return null;
        }

        public string DispatchScoutNearestFog(NodeId colonyId)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Không tìm thấy tổ.";
            if (FreeScouts(col) < 1) return "Hết Ong Trinh Sát! Hãy tuyển thêm Ong Trinh Sát tại Buồng Ấu Trùng (dùng 1 lần).";
            Vector3 colPos = NodeWorldPos(colonyId);
            NodeId best = (NodeId)(-1);
            float bestDist = float.MaxValue;
            foreach (var n in State.nodes)
            {
                if (n.discovered) continue;
                // Avoid sending two scouts to the exact same fogged node if another fogged node exists
                if (State.squads.Any(s => s.task == SquadTask.Scout && s.targetNode == n.id)) continue;
                float d = Vector3.Distance(colPos, NodeWorldPos(n.id));
                if (d < bestDist) { bestDist = d; best = n.id; }
            }
            if ((int)best < 0)
            {
                foreach (var n in State.nodes)
                {
                    if (n.discovered) continue;
                    float d = Vector3.Distance(colPos, NodeWorldPos(n.id));
                    if (d < bestDist) { bestDist = d; best = n.id; }
                }
            }
            if ((int)best < 0) return "Toàn bộ khu vực trên bản đồ đã được soi sáng!";
            return DispatchSquad(colonyId, best, SquadTask.Scout, ResourceType.Nectar, 0, 1, 0, false, SpecialistId.None, MutationId.None);
        }

        // Any open empty hex cell on an unlocked tier can be directly tapped and built on!
        public bool CanBuildInCell(ColonyData col, int cellIdx, int tier = 1)
        {
            if (col == null) return false;
            var arr = col.GetCellsForTier(tier);
            int max = col.GetCellCountForTier(tier);
            if (arr == null || cellIdx < 0 || cellIdx >= max) return false;
            return arr[cellIdx].room == RoomType.Empty;
        }

        public string BuildRoom(NodeId colonyId, int cellIdx, RoomType room, int tier = 1)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Không tìm thấy tổ.";
            if (!BeeKingDefs.Rooms.TryGetValue(room, out var def) || room == RoomType.QueenChamber || room == RoomType.Empty)
                return "Loại phòng không hợp lệ.";
            var arr = col.GetCellsForTier(tier);
            if (!CanBuildInCell(col, cellIdx, tier) && !(col.queuedBuildCell == cellIdx && col.queuedBuildTier == tier))
                return "Ô sáp đã có công trình hoặc tầng chưa mở.";
            if (arr[cellIdx].room != RoomType.Empty) return "Ô sáp đã có công trình.";
            if (col.CountRooms(room) >= def.maxPerColony) return "Đã đạt giới hạn phòng loại này.";
            if (col.queenLevel < def.minQueenLevel) return $"Cần Buồng Chúa cấp {def.minQueenLevel}.";
            if (State.mode == GameMode.Campaign && State.chapter < def.minChapter) return $"Mở khóa ở Chương {def.minChapter}.";
            if (col.wax < def.waxCost || col.pollen < def.pollenCost)
                return $"Thiếu {Mathf.Max(0, def.waxCost - col.wax)} sáp{(def.pollenCost > col.pollen ? $" và {def.pollenCost - col.pollen} phấn" : "")}.";

            bool hasActiveBuild = col.CountBuildingWorkers() > 0;
            if (hasActiveBuild)
            {
                if (col.queuedBuildRoom != RoomType.Empty) return "Hàng xây chỉ cho xếp tối đa 1 phòng chờ.";
                col.wax -= def.waxCost;
                col.pollen -= def.pollenCost;
                col.queuedBuildRoom = room;
                col.queuedBuildCell = cellIdx;
                col.queuedBuildTier = tier;
                arr[cellIdx].room = room;
                arr[cellIdx].roomLevel = 1;
                arr[cellIdx].assignedCaste = BeeRole.Worker;
                arr[cellIdx].buildDuration = def.buildSeconds;
                arr[cellIdx].buildLeft = def.buildSeconds;
                OnAudioEvent?.Invoke("QueueAdd");
                Notify("Đã xếp phòng vào hàng chờ xây.");
                return null;
            }

            if (FreeWorkers(col) < 1) return "Cần 1 Ong Thợ rảnh để thi công.";
            col.wax -= def.waxCost;
            col.pollen -= def.pollenCost;
            arr[cellIdx].room = room;
            arr[cellIdx].roomLevel = 1;
            arr[cellIdx].assignedCaste = BeeRole.Worker;
            arr[cellIdx].buildDuration = def.buildSeconds;
            arr[cellIdx].buildLeft = def.buildSeconds;
            OnAudioEvent?.Invoke("BuildStart");
            Notify($"Đã cử thợ xây {def.nameVi}.");
            return null;
        }

        public string CancelBuild(NodeId colonyId, int cellIdx, int tier = 1)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Ô không hợp lệ.";
            var arr = col.GetCellsForTier(tier);
            if (arr == null || cellIdx < 0 || cellIdx >= arr.Length) return "Ô không hợp lệ.";
            var cell = arr[cellIdx];
            if (cell.room == RoomType.Empty || cell.IsReady) return "Phòng không ở trạng thái đang xây.";
            var def = BeeKingDefs.Rooms[cell.room];
            bool isWaiting = col.queuedBuildCell == cellIdx && col.queuedBuildTier == tier;
            if (isWaiting)
            {
                col.wax = Mathf.Min(col.WaxCap, col.wax + def.waxCost);
                col.pollen = Mathf.Min(col.PollenCap, col.pollen + def.pollenCost);
                col.queuedBuildRoom = RoomType.Empty;
                col.queuedBuildCell = -1;
            }
            else
            {
                col.wax = Mathf.Min(col.WaxCap, col.wax + def.waxCost / 2);
                col.pollen = Mathf.Min(col.PollenCap, col.pollen + def.pollenCost / 2);
            }
            cell.room = RoomType.Empty;
            cell.buildLeft = 0f;
            cell.buildDuration = 0f;
            PromoteQueuedBuildIfIdle(col);
            OnAudioEvent?.Invoke("QueueCancel");
            Notify(isWaiting ? "Đã hủy phòng chờ (hoàn 100%)." : "Đã hủy xây dựng (hoàn 50%).");
            return null;
        }

        void PromoteQueuedBuildIfIdle(ColonyData col)
        {
            if (col.queuedBuildRoom != RoomType.Empty && col.CountBuildingWorkers() == 0 && FreeWorkers(col) >= 1)
            {
                col.queuedBuildRoom = RoomType.Empty;
                col.queuedBuildCell = -1;
            }
        }

        // Cross-Tier Free Move OR Swap for ANY Ready Room — INCLUDING QueenChamber & BroodChamber!
        public string RelocateRoom(NodeId colonyId, int fromTier, int fromCell, int toTier, int toCell)
        {
            var col = GetColony(colonyId);
            if (col == null) return "Không tìm thấy tổ.";
            var srcArr = col.GetCellsForTier(fromTier);
            var dstArr = col.GetCellsForTier(toTier);
            int srcMax = col.GetCellCountForTier(fromTier);
            int dstMax = col.GetCellCountForTier(toTier);
            if (srcArr == null || dstArr == null || fromCell < 0 || fromCell >= srcMax || toCell < 0 || toCell >= dstMax)
                return "Ô hoặc tầng đích chưa mở khóa!";
            if (fromTier == toTier && fromCell == toCell) return "Đã chọn cùng một ô.";

            var src = srcArr[fromCell];
            var dst = dstArr[toCell];
            if (src.room == RoomType.Empty || !src.IsReady) return "Chỉ di chuyển được buồng đã xây xong.";
            if (dst.buildLeft > 0f || src.buildLeft > 0f) return "Không thể hoán đổi khi phòng đang thi công.";

            // Swap all room metadata + queues cleanly!
            var tmpRoom = dst.room;
            var tmpCaste = dst.assignedCaste;
            var tmpLv = dst.roomLevel;
            var tmpMam = dst.mamAssigned;
            var tmpBorer = dst.hasWaxBorer;
            var tmpQueue = new List<BroodBatchData>(dst.queue);

            dst.room = src.room;
            dst.assignedCaste = src.assignedCaste;
            dst.roomLevel = src.roomLevel;
            dst.mamAssigned = src.mamAssigned;
            dst.hasWaxBorer = src.hasWaxBorer;
            dst.queue = new List<BroodBatchData>(src.queue);

            src.room = tmpRoom;
            src.assignedCaste = tmpCaste;
            src.roomLevel = tmpLv;
            src.mamAssigned = tmpMam;
            src.hasWaxBorer = tmpBorer;
            src.queue = tmpQueue;

            State.telemetry.quartersReassigned++;
            OnAudioEvent?.Invoke("UI_Confirm");
            string movedName = BeeKingDefs.Rooms[dst.room].nameVi;
            string bonus = (dst.room == RoomType.QueenChamber || dst.room == RoomType.BroodChamber) && toTier >= 2
                ? " (Tầng 2: tăng phòng thủ tầng sâu -30% sát thương!)"
                : "";
            Notify(tmpRoom == RoomType.Empty
                ? $"Đã chuyển {movedName} sang Tầng {toTier} · Ô #{toCell + 1}!{bonus}"
                : $"Đã đổi chỗ {movedName} <-> {BeeKingDefs.Rooms[tmpRoom].nameVi}!{bonus}");
            return null;
        }

        public void GetOrderCost(ColonyData col, OrderType order, out int nectar, out int pollen, out int wax, out float seconds, out int popUnits)
        {
            nectar = pollen = wax = popUnits = 0;
            seconds = 0f;
            switch (order)
            {
                case OrderType.Worker: CopyRoleCost(BeeRole.Worker, out nectar, out pollen, out seconds, out popUnits); break;
                case OrderType.Scout: CopyRoleCost(BeeRole.Scout, out nectar, out pollen, out seconds, out popUnits); break;
                case OrderType.Guard: CopyRoleCost(BeeRole.Guard, out nectar, out pollen, out seconds, out popUnits); break;
                case OrderType.VenomSpitter: CopyRoleCost(BeeRole.VenomSpitter, out nectar, out pollen, out seconds, out popUnits); break;
                case OrderType.ArmorTank: CopyRoleCost(BeeRole.ArmorTank, out nectar, out pollen, out seconds, out popUnits); break;
                case OrderType.WindAssassin: CopyRoleCost(BeeRole.WindAssassin, out nectar, out pollen, out seconds, out popUnits); break;
                case OrderType.PollenMage: CopyRoleCost(BeeRole.PollenMage, out nectar, out pollen, out seconds, out popUnits); break;
                case OrderType.Larva: nectar = 2; pollen = 0; seconds = 9f; popUnits = 0; break;
                case OrderType.YoungQueen: CopyRoleCost(BeeRole.YoungQueen, out nectar, out pollen, out seconds, out popUnits); break;
                case OrderType.WaxPress: nectar = 4; seconds = 10f; break;
                case OrderType.QueenUpgrade:
                    nectar = col.queenLevel == 1 ? 12 : 20;
                    wax = col.queenLevel == 1 ? 6 : 8;
                    seconds = col.queenLevel == 1 ? 30f : 45f;
                    break;
            }
        }

        static void CopyRoleCost(BeeRole r, out int nec, out int pol, out float sec, out int pop)
        {
            var s = BeeKingDefs.Roles[r];
            nec = s.nectarCost; pol = s.pollenCost; sec = s.trainSeconds; pop = s.batchCount;
        }

        public string EnqueueOrder(NodeId colonyId, int cellIdx, OrderType order, int tier = 1)
        {
            var col = GetColony(colonyId);
            var arr = col?.GetCellsForTier(tier);
            int max = col?.GetCellCountForTier(tier) ?? 0;
            if (col == null || arr == null || cellIdx < 0 || cellIdx >= max) return "Ô không hợp lệ.";
            var cell = arr[cellIdx];
            if (!cell.IsReady) return "Phòng chưa sẵn sàng.";
            if (cell.hasWaxBorer) return "Phòng đang bị Bọ Phá Sáp quấy nhiễu!";

            RoomType expected = order == OrderType.WaxPress ? RoomType.WaxWorkshop :
                                order == OrderType.QueenUpgrade ? RoomType.QueenChamber :
                                order == OrderType.YoungQueen ? RoomType.YoungQueenChamber : RoomType.BroodChamber;
            if (cell.room != expected) return "Chọn đúng loại phòng để giao lệnh.";

            if (order == OrderType.ArmorTank && !IsRoleUnlocked(BeeRole.ArmorTank)) return "Cần mở Đột Biến [Giáp Sáp] trước!";
            if (order == OrderType.WindAssassin && !IsRoleUnlocked(BeeRole.WindAssassin)) return "Cần mở Đột Biến [Cánh Gió] trước!";
            if (order == OrderType.PollenMage && !IsRoleUnlocked(BeeRole.PollenMage)) return "Cần mở Đột Biến [Giỏ Phấn Lớn] trước!";

            if (order == OrderType.YoungQueen)
            {
                int pendingYq = col.EnumerateAllCells().Sum(c => c.queue.Count(b => b.order == OrderType.YoungQueen));
                if (col.youngQueens + pendingYq > 0) return "Mỗi tổ chỉ giữ tối đa 1 Chúa Non.";
            }

            if (order == OrderType.QueenUpgrade)
            {
                if (col.queenLevel >= 3) return "Buồng Chúa đã đạt cấp tối đa.";
                if (cell.queue.Count > 0) return "Đang nâng cấp Buồng Chúa.";
            }

            if (cell.queue.Count >= 3) return "Hàng đợi phòng đã đầy (tối đa 3).";

            GetOrderCost(col, order, out int nec, out int pol, out int wx, out float sec, out int pop);
            if (pop > 0)
            {
                BeeRole rRole = OrderToRole(order);
                int roleCur = col.GetRoleTotalCount(rRole);
                int roleCap = col.GetRoleHousingCap(rRole);
                if (roleCur + pop > roleCap)
                    return $"Ô Ở của {BeeKingDefs.Roles[rRole].nameVi} đã đầy ({roleCur}/{roleCap})! Hãy xây thêm Ô Ở Đàn Ong.";
            }
            if (pop > 0 && col.TotalPopulation + col.ReservedPopulation() + pop > col.PopCap)
                return "Đã đạt trần dân số! Nâng Buồng Chúa hoặc mở Tổ Tầng 2.";

            if (order == OrderType.WaxPress)
            {
                int pendingPress = col.EnumerateAllCells().Sum(c => c.queue.Count(b => b.order == OrderType.WaxPress));
                if (col.wax + 2 * (1 + pendingPress) > col.WaxCap) return "Kho Sáp không đủ chỗ chứa.";
            }

            if (col.nectar < nec || col.pollen < pol || col.wax < wx)
                return $"Thiếu nguyên liệu (cần {nec} Mật{(pol > 0 ? $", {pol} Phấn" : "")}{(wx > 0 ? $", {wx} Sáp" : "")}).";

            col.nectar -= nec; col.pollen -= pol; col.wax -= wx;
            cell.queue.Add(new BroodBatchData
            {
                batchId = NewId("batch"),
                order = order,
                timeLeft = sec,
                totalDuration = sec
            });
            OnAudioEvent?.Invoke("QueueAdd");
            Notify("Đã thêm vào hàng đợi.");
            return null;
        }

        static BeeRole OrderToRole(OrderType order) => order switch
        {
            OrderType.Scout => BeeRole.Scout,
            OrderType.Guard => BeeRole.Guard,
            OrderType.VenomSpitter => BeeRole.VenomSpitter,
            OrderType.ArmorTank => BeeRole.ArmorTank,
            OrderType.WindAssassin => BeeRole.WindAssassin,
            OrderType.PollenMage => BeeRole.PollenMage,
            OrderType.YoungQueen => BeeRole.YoungQueen,
            _ => BeeRole.Worker
        };

        public string CancelOrder(NodeId colonyId, int cellIdx, int queueIdx, int tier = 1)
        {
            var col = GetColony(colonyId);
            var arr = col?.GetCellsForTier(tier);
            if (col == null || arr == null || cellIdx < 0 || cellIdx >= arr.Length) return "Ô không hợp lệ.";
            var cell = arr[cellIdx];
            if (queueIdx < 0 || queueIdx >= cell.queue.Count) return "Mục hàng đợi không tồn tại.";
            var b = cell.queue[queueIdx];
            GetOrderCost(col, b.order, out int nec, out int pol, out int wx, out _, out _);
            float ratio = queueIdx == 0 ? 0.5f : 1f;
            col.nectar = Mathf.Min(col.NectarCap, col.nectar + Mathf.FloorToInt(nec * ratio));
            col.pollen = Mathf.Min(col.PollenCap, col.pollen + Mathf.FloorToInt(pol * ratio));
            col.wax = Mathf.Min(col.WaxCap, col.wax + Mathf.FloorToInt(wx * ratio));
            cell.queue.RemoveAt(queueIdx);
            OnAudioEvent?.Invoke("QueueCancel");
            Notify(queueIdx == 0 ? "Đã hủy mẻ đang chạy (hoàn 50%)." : "Đã hủy mục chờ (hoàn 100%).");
            return null;
        }

        public string AssignMamToCell(NodeId colonyId, int cellIdx, int tier = 1)
        {
            if (!State.unlockedSpecialists.Contains(SpecialistId.Mam)) return "Chưa mở khóa Mầm.";
            var col = GetColony(colonyId);
            var arr = col?.GetCellsForTier(tier);
            int max = col?.GetCellCountForTier(tier) ?? 0;
            if (col == null || arr == null || cellIdx < 0 || cellIdx >= max) return "Ô không hợp lệ.";
            var cell = arr[cellIdx];
            if (!cell.IsReady || (cell.room != RoomType.BroodChamber && cell.room != RoomType.YoungQueenChamber))
                return "Chỉ gán Mầm vào Buồng Ấu Trùng hoặc Buồng Chúa Non.";
            if (cell.mamAssigned) { cell.mamAssigned = false; Notify("Mầm đã quay về nghỉ."); return null; }
            if (IsSpecialistBusy(SpecialistId.Mam)) return "Mầm đang phụ trách một buồng khác.";
            cell.mamAssigned = true;
            OnAudioEvent?.Invoke("UI_Confirm");
            Notify("Mầm tăng tốc 25% cho hàng ấp này.");
            return null;
        }

        public string PinDanceRoute(NodeId colonyId, NodeId target, ResourceType resource, int workers, int guards)
        {
            var col = GetColony(colonyId);
            if (col == null || col.CountReadyRooms(RoomType.DanceFloor) == 0) return "Cần xây Sàn Vũ Điệu trước.";
            var node = GetNode(target);
            if (node == null || !node.discovered || BeeKingDefs.Nodes[target].type != NodeType.FlowerPatch)
                return "Chọn bãi hoa đã dò để ghim tuyến.";
            col.hasPinnedRoute = true;
            col.pinnedTarget = target;
            col.pinnedResource = resource;
            col.pinnedWorkers = Mathf.Clamp(workers, 1, Mathf.Max(1, col.workers));
            col.pinnedGuards = Mathf.Clamp(guards, 0, Mathf.Max(1, col.guards));
            col.stopAfterCurrentTrip = false;
            OnAudioEvent?.Invoke("Dance");
            Notify($"Đã ghim tuyến lặp tới {BeeKingDefs.Nodes[target].nameVi}.");
            return null;
        }

        public void ToggleStopDanceAfterTrip(NodeId colonyId)
        {
            var col = GetColony(colonyId);
            if (col == null) return;
            col.stopAfterCurrentTrip = !col.stopAfterCurrentTrip;
            if (col.stopAfterCurrentTrip) Notify("Sẽ dừng lặp sau chuyến đang bay.");
        }

        public string UnlockMutation(MutationId id)
        {
            if (id == MutationId.None) return "Đặc tính không hợp lệ.";
            if (State.unlockedMutations.Contains(id)) return "Đã mở khóa đặc tính này.";
            var def = BeeKingDefs.Mutations[id];
            if (State.mode == GameMode.Campaign && State.chapter < def.minChapter) return $"Mở khóa từ Chương {def.minChapter}.";
            if (def.prerequisite != MutationId.None && !State.unlockedMutations.Contains(def.prerequisite))
                return $"Cần mở {BeeKingDefs.Mutations[def.prerequisite].nameVi} trước.";
            if (State.adaptationMarks < def.markCost) return $"Cần {def.markCost} Dấu Thích Nghi.";

            bool spawnsNewSpecies = def.unlocksRole != BeeRole.Worker;
            bool hasInstitute = State.colonies.Any(c => c.isOwned && c.CountReadyRooms(RoomType.MutationInstitute) > 0);
            // ONLY mutations that evolve a NEW bee species require Mutation Institute; basic 3-species upgrades do NOT!
            if (spawnsNewSpecies && !hasInstitute)
                return $"Cần xây [Viện Chuyển Dạng] trong tổ trước mới có thể đột biến sinh loài mới ({BeeKingDefs.Roles[def.unlocksRole].nameVi})!";

            State.adaptationMarks -= def.markCost;
            State.unlockedMutations.Add(id);
            OnAudioEvent?.Invoke("MutationUnlock");
            if (spawnsNewSpecies)
            {
                Notify($"Đã mở đột biến {def.nameVi} & MỞ KHÓA {BeeKingDefs.Roles[def.unlocksRole].nameVi}! Hãy xây [Ô Ở Đàn Ong] cho loài mới trước khi tuyển!");
                OnNewSpeciesUnlocked?.Invoke(def.unlocksRole);
            }
            else
            {
                Notify($"Đã mở nâng cấp cơ bản: {def.nameVi}!");
            }
            return null;
        }

        public string ClearWaxBorer(NodeId colonyId, int cellIdx, bool useGuards, int tier = 1)
        {
            var col = GetColony(colonyId);
            var arr = col?.GetCellsForTier(tier);
            int max = col?.GetCellCountForTier(tier) ?? 0;
            if (col == null || arr == null || cellIdx < 0 || cellIdx >= max) return "Ô không hợp lệ.";
            var cell = arr[cellIdx];
            if (!cell.hasWaxBorer) return "Phòng này không có Bọ Phá Sáp.";
            if (useGuards) { if (FreeGuards(col) < 2) return "Cần 2 Vệ Binh rảnh trong tổ."; }
            else { if (FreeWorkers(col) < 2) return "Cần 2 Ong Thợ rảnh trong tổ."; }

            cell.hasWaxBorer = false;
            cell.borerCrackLeft = 0f;
            cell.borerStallLeft = 0f;
            foreach (var th in State.threats)
                if (th.isActive && th.type == ThreatType.WaxBorer && th.targetColony == colonyId && th.targetCellIndex == cellIdx)
                    th.isActive = false;
            OnAudioEvent?.Invoke("BattleWon");
            Notify("Đã dọn sạch Bọ Phá Sáp!");
            return null;
        }

        public List<NodeId> FindRoute(NodeId from, NodeId to, bool allowDetourLua, bool preferWestBypass, out float totalDistance)
        {
            totalDistance = 0f;
            if (from == to) return new List<NodeId> { from };

            // Bees fly through the air — always take the true shortest Euclidean straight-line path!
            // (Avoids looping through arbitrary static graph edges that don't match the procedural 3D map layout.)
            float directDist = Mathf.Max(6f, Vector3.Distance(NodeWorldPos(from), NodeWorldPos(to)));

            // Optional C6 West Bypass only if explicitly requested and it is not a huge detour
            if (preferWestBypass && from != NodeId.DitchHollow && to != NodeId.DitchHollow && GetNode(NodeId.DitchHollow) != null)
            {
                float viaWest = Mathf.Max(6f, Vector3.Distance(NodeWorldPos(from), NodeWorldPos(NodeId.DitchHollow)))
                              + Mathf.Max(6f, Vector3.Distance(NodeWorldPos(NodeId.DitchHollow), NodeWorldPos(to)));
                if (viaWest <= directDist * 1.45f)
                {
                    totalDistance = viaWest;
                    return new List<NodeId> { from, NodeId.DitchHollow, to };
                }
            }

            totalDistance = directDist;
            return new List<NodeId> { from, to };
        }

        public float EstimateDirectFlightSeconds(NodeId from, NodeId to, float speedMps = 4.2f)
        {
            if (from == to) return 0f;
            float dist = Mathf.Max(6f, Vector3.Distance(NodeWorldPos(from), NodeWorldPos(to)));
            return dist / Mathf.Max(1.0f, speedMps);
        }

        public float EstimateRemainingFlightSeconds(SquadData sq)
        {
            if (sq == null) return 0f;
            if (sq.state != SquadState.MovingToTarget && sq.state != SquadState.ReturningHome) return 0f;
            bool returning = sq.state == SquadState.ReturningHome;
            float spd = ComputeSquadSpeed(sq, returning);
            float remDist = Mathf.Max(0f, (1f - Mathf.Clamp01(sq.segmentProgress)) * Mathf.Max(0.5f, sq.segmentDistance));
            if (sq.routePath != null && sq.routeIndex + 1 < sq.routePath.Count)
            {
                for (int i = sq.routeIndex + 1; i + 1 < sq.routePath.Count; i++)
                    remDist += EdgeDistance(sq.routePath[i], sq.routePath[i + 1], sq.useDetour, sq.useWestBypass);
            }
            return remDist / Mathf.Max(1.0f, spd);
        }

        public bool HasBlessing(BlessingId id) => State?.activeBlessings != null && State.activeBlessings.Contains(id);
        public int MaxBlessingsCurrentMap => State != null ? BeeKingDefs.MaxBlessingsForChapter(State.chapter, State.mode) : 4;
        public bool CanGainMoreBlessings => State != null && (State.activeBlessings != null ? State.activeBlessings.Count : 0) < MaxBlessingsCurrentMap;

        public List<BlessingId> DrawBlessingChoices(int count = 3)
        {
            var picks = new List<BlessingId>();
            if (!CanGainMoreBlessings) return picks;
            var pool = new List<BlessingId>();
            foreach (var kv in BeeKingDefs.Blessings)
                if (!HasBlessing(kv.Key)) pool.Add(kv.Key);
            int take = Mathf.Min(count, pool.Count);

            // Deterministic seeded draft on Daily Run so every player sees identical card choices!
            System.Random dailyRng = (State != null && State.isDailyRun && State.dailySeed != 0)
                ? new System.Random(State.dailySeed ^ ((State.dailyDraftCursor + 1) * 7919))
                : null;
            if (dailyRng != null) State.dailyDraftCursor++;

            for (int i = 0; i < take; i++)
            {
                int idx = dailyRng != null ? dailyRng.Next(0, pool.Count) : UnityEngine.Random.Range(0, pool.Count);
                picks.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return picks;
        }

        public string SelectBlessing(BlessingId id)
        {
            if (State == null) return "Không tìm thấy dữ liệu.";
            if (State.activeBlessings == null) State.activeBlessings = new List<BlessingId>();
            if (State.activeBlessings.Contains(id)) return "Phước lành này đã được kích hoạt.";
            if (State.activeBlessings.Count >= MaxBlessingsCurrentMap)
                return $"Đã đạt giới hạn tối đa {MaxBlessingsCurrentMap} thẻ Phước Lành trên bản đồ này!";
            var synSet = BeeKingDefs.GetBlessingSynergy(id);
            int beforeSyn = BeeKingDefs.CountSynergyOwned(State.activeBlessings, synSet);
            State.activeBlessings.Add(id);

            if (id == BlessingId.HiveFortress)
            {
                foreach (var c in State.colonies)
                {
                    if (c == null || !c.isOwned) continue;
                    c.bonusHiveMaxHp += 24;
                    c.hiveHp = Mathf.Min(c.HiveMaxHp, c.hiveHp + 24);
                }
            }
            else if (id == BlessingId.GoldenLarvaBloom && MotherColony != null)
            {
                MotherColony.pendingLarvae = Mathf.Min(12, MotherColony.pendingLarvae + 1);
                MotherColony.nectar = Mathf.Min(MotherColony.NectarCap, MotherColony.nectar + 8);
            }

            string bName = BeeKingDefs.Blessings.TryGetValue(id, out var bd) ? bd.nameVi : id.ToString();
            bool justActivatedSynergy = synSet != BlessingSynergySet.None && beforeSyn < 2 && BeeKingDefs.CountSynergyOwned(State.activeBlessings, synSet) >= 2;
            OnAudioEvent?.Invoke(justActivatedSynergy ? "ChapterClear" : "MutationUnlock");
            if (justActivatedSynergy && BeeKingDefs.BlessingSynergies.TryGetValue(synSet, out var synDef))
                Notify($"KÍCH HOẠT COMBO [{synDef.nameVi.ToUpper()}]! {synDef.bonusDescVi}");
            else
                Notify($"PHƯỚC LÀNH PHẤN HOA: [{bName}] đã kích hoạt!");
            OnStateChanged?.Invoke();
            return null;
        }

        void ApplyBlessingsToBattle(SwarmBattle b)
        {
            if (b == null) return;
            b.hasVenomChainBurst = HasBlessing(BlessingId.VenomChainBurst);
            b.hasWaxShieldPollen = HasBlessing(BlessingId.WaxShieldPollen);
            b.hasAssassinCritReset = HasBlessing(BlessingId.AssassinCritReset);
            b.hasThornCarapace = HasBlessing(BlessingId.ThornCarapace);
            b.hasRoyalFrenzy = HasBlessing(BlessingId.RoyalFrenzy);
            b.hasHiveFortress = HasBlessing(BlessingId.HiveFortress);
            b.hasTwinVenomBolt = HasBlessing(BlessingId.TwinVenomBolt);
            b.hasVenomSynergy = BeeKingDefs.IsSynergyActive(State?.activeBlessings, BlessingSynergySet.VenomStrikeSet);
            b.hasFortressSynergy = BeeKingDefs.IsSynergyActive(State?.activeBlessings, BlessingSynergySet.WaxFortressSet);
            if (b.hasAssassinCritReset) b.playerCritChanceBonus += 0.05f;
            if (b.hasVenomSynergy)
            {
                b.playerBleedDmgBonus += 1;
                b.playerCritChanceBonus += 0.04f;
            }
        }

        public float ComputeSquadSpeed(SquadData sq, bool isReturning)
        {
            float baseMin = float.MaxValue;
            if (sq.workers > 0) baseMin = Mathf.Min(baseMin, BeeKingDefs.Roles[BeeRole.Worker].speedMps);
            if (sq.scouts > 0) baseMin = Mathf.Min(baseMin, BeeKingDefs.Roles[BeeRole.Scout].speedMps);
            if (sq.guards > 0) baseMin = Mathf.Min(baseMin, sq.mutation == MutationId.WaxArmor ? 2.6f : BeeKingDefs.Roles[BeeRole.Guard].speedMps);
            if (sq.venomSpitters > 0) baseMin = Mathf.Min(baseMin, BeeKingDefs.Roles[BeeRole.VenomSpitter].speedMps);
            if (sq.armorTanks > 0) baseMin = Mathf.Min(baseMin, BeeKingDefs.Roles[BeeRole.ArmorTank].speedMps);
            if (sq.windAssassins > 0) baseMin = Mathf.Min(baseMin, BeeKingDefs.Roles[BeeRole.WindAssassin].speedMps);
            if (sq.pollenMages > 0) baseMin = Mathf.Min(baseMin, BeeKingDefs.Roles[BeeRole.PollenMage].speedMps);
            if (sq.youngQueens > 0) baseMin = Mathf.Min(baseMin, BeeKingDefs.Roles[BeeRole.YoungQueen].speedMps);
            if (baseMin > 100f) baseMin = 3f;

            float mult = 1f;
            if (HasBlessing(BlessingId.SwiftForager) && (sq.workers > 0 || sq.scouts > 0) && sq.TotalCombatCount == 0) mult *= 1.20f;
            if (sq.mutation == MutationId.LargePollenBasket && isReturning && sq.cargoType == ResourceType.Pollen && sq.cargoAmount > 0) mult *= 0.85f;
            if (sq.mutation == MutationId.SilkPollen) mult *= 0.90f;
            if (sq.mutation == MutationId.WindWings) mult *= (sq.cargoAmount == 0 ? 1.25f : 0.90f);

            if (State.windActiveLeft > 0f && sq.routePath != null && sq.routePath.Contains(NodeId.DitchHollow))
            {
                if (sq.mutation == MutationId.DurableWings && !sq.durableWindUsedThisTrip) sq.durableWindUsedThisTrip = true;
                else mult *= 0.60f;
            }
            return Mathf.Max(1.0f, baseMin * mult);
        }

        public int ComputeSquadMaxCargo(SquadData sq)
        {
            if (sq.workers <= 0) return 0;
            int perWorker = 2;
            if (sq.mutation == MutationId.LargePollenBasket && sq.cargoType == ResourceType.Pollen) perWorker = 3;
            if (sq.mutation == MutationId.ExpandedHoneyCrop && sq.cargoType == ResourceType.Nectar) perWorker = 3;
            int cap = sq.workers * perWorker + (HasBlessing(BlessingId.SwiftForager) ? 1 : 0);
            if (sq.mutation == MutationId.MistAntennae && sq.scouts > 0) cap = Mathf.Max(0, cap - 2);
            return cap;
        }

        public void EstimateExpedition(NodeId from, NodeId to, int workers, int scouts, int guards, bool youngQueen,
            ResourceType cargoType, MutationId mutation, SpecialistId specialist, bool westBypass,
            out float roundTripSec, out int maxCargo, out bool valid, int venomSpitters = 0,
            int armorTanks = 0, int windAssassins = 0, int pollenMages = 0)
        {
            valid = false; roundTripSec = 0f; maxCargo = 0;
            var path = FindRoute(from, to, specialist == SpecialistId.Lua, westBypass, out float dist);
            if (path == null) return;
            var tmp = new SquadData
            {
                workers = workers, scouts = scouts, guards = guards, venomSpitters = venomSpitters,
                armorTanks = armorTanks, windAssassins = windAssassins, pollenMages = pollenMages,
                youngQueens = youngQueen ? 1 : 0,
                cargoType = cargoType, mutation = mutation, cargoAmount = 0
            };
            float spdOut = ComputeSquadSpeed(tmp, false);
            tmp.cargoAmount = 1;
            float spdBack = ComputeSquadSpeed(tmp, true);
            maxCargo = ComputeSquadMaxCargo(tmp);
            float taskTime = (scouts > 0 && workers == 0 && tmp.TotalCombatCount == 0)
                ? (mutation == MutationId.MistAntennae ? BeeKingDefs.FastScoutSeconds : BeeKingDefs.BaseScoutSeconds)
                : (mutation == MutationId.ExpandedHoneyCrop && cargoType == ResourceType.Nectar ? BeeKingDefs.ExtendedHarvestSeconds : BeeKingDefs.BaseHarvestSeconds);
            roundTripSec = dist / spdOut + taskTime + dist / spdBack;
            valid = true;
        }

        // NO arbitrary 8-bee ceiling on combat dispatches — players can deploy ALL ready combat bees!
        public string DispatchSquad(NodeId homeColonyId, NodeId targetNodeId, SquadTask task, ResourceType cargoType,
            int workers, int scouts, int guards, bool includeYoungQueen, SpecialistId specialist, MutationId mutation,
            bool useWestBypass = false, bool isAutoLoop = false, string presetName = null,
            int venomSpitters = 0, int armorTanks = 0, int windAssassins = 0, int pollenMages = 0)
        {
            var col = GetColony(homeColonyId);
            if (col == null) return "Không tìm thấy tổ xuất phát.";
            if (ActiveSquadsFrom(homeColonyId) >= BeeKingDefs.MaxActiveSquadsPerColony)
                return $"Mỗi tổ tối đa {BeeKingDefs.MaxActiveSquadsPerColony} đội đang hoạt động.";

            int combatTotal = guards + venomSpitters + armorTanks + windAssassins + pollenMages;
            int regTotal = workers + scouts + combatTotal;
            if (regTotal <= 0 && !includeYoungQueen) return "Chọn ít nhất 1 ong để xuất phát.";

            if (workers > FreeWorkers(col) || scouts > FreeScouts(col) || guards > FreeGuards(col) ||
                venomSpitters > FreeVenomSpitters(col) || armorTanks > FreeArmorTanks(col) ||
                windAssassins > FreeWindAssassins(col) || pollenMages > FreePollenMages(col) ||
                (includeYoungQueen && FreeYoungQueens(col) < 1))
                return "Không đủ quân sẵn sàng tại tổ.";

            if (specialist != SpecialistId.None && (!State.unlockedSpecialists.Contains(specialist) || IsSpecialistBusy(specialist)))
                return "Ong chuyên hóa chưa sẵn sàng hoặc đang đi làm nhiệm vụ khác.";
            if (mutation != MutationId.None && !State.unlockedMutations.Contains(mutation))
                return "Đặc tính đột biến chưa được mở khóa.";

            var targetNode = GetNode(targetNodeId);
            if (targetNode == null) return "Đích không hợp lệ.";
            if (!col.isMotherHive && (task == SquadTask.Reinforce || task == SquadTask.Escort || task == SquadTask.Settle || combatTotal > 0 || targetNode.strongholdActive || targetNode.miniBossPresent))
                return "Quân Tổ Con chỉ dùng để hỗ trợ thủ nhà — không thể mang đi tấn công! Hãy xuất quân từ Tổ Mẹ.";
            if (task == SquadTask.Scout && scouts < 1) return "Nhiệm vụ dò đường cần ít nhất 1 Trinh Sát.";
            if (task != SquadTask.Scout && !targetNode.discovered)
                return "Khu vực đang phủ sương mù! Hãy cử Ong Trinh Sát mở sương để lộ diện kẻ địch trước!";

            if (task == SquadTask.Settle)
            {
                int ownedSubs = State.colonies.Count(c => c.isOwned && !c.isMotherHive);
                int maxSubs = BeeKingDefs.MaxSubColoniesForMode(State.mode);
                if (ownedSubs >= maxSubs) return $"Tối đa {maxSubs} tổ con trong chế độ này.";
                if (BeeKingDefs.Nodes[targetNodeId].type != NodeType.EmptyHollow) return "Chỉ tách đàn tại hốc cây trống.";
                if (targetNode.isOwned) return "Hốc này đã là tổ của bạn.";
                if (targetNode.strongholdActive) return "Hốc này đang bị kẻ địch chiếm giữ — hãy đánh chiếm trước rồi mới gửi đoàn lập Tổ Con!";
                if (!includeYoungQueen || workers < BeeKingDefs.SettleMinWorkers || combatTotal < BeeKingDefs.SettleMinGuards || scouts < BeeKingDefs.SettleMinScouts)
                    return $"Tách đàn cần 1 Chúa Non + {BeeKingDefs.SettleMinWorkers} Thợ + {BeeKingDefs.SettleMinGuards} Vệ Binh + {BeeKingDefs.SettleMinScouts} Trinh Sát.";
                if (col.nectar < BeeKingDefs.SettleNectarCost || col.pollen < BeeKingDefs.SettlePollenCost || col.wax < BeeKingDefs.SettleWaxCost)
                    return $"Tách đàn cần {BeeKingDefs.SettleNectarCost} Mật + {BeeKingDefs.SettlePollenCost} Phấn + {BeeKingDefs.SettleWaxCost} Sáp để Tổ Con tự phát triển.";
            }

            if (task == SquadTask.Forage && workers <= 0) return "Cần ít nhất 1 Ong Thợ để thu hoạch.";
            if (task == SquadTask.Escort && combatTotal <= 0) return "Đội hộ tống cần ít nhất 1 quân chiến đấu.";

            var path = FindRoute(homeColonyId, targetNodeId, specialist == SpecialistId.Lua, useWestBypass, out _);
            if (path == null || path.Count < 2) path = new List<NodeId> { homeColonyId, targetNodeId };

            var sq = new SquadData
            {
                squadId = NewId("sq"),
                nameVi = presetName ?? (task == SquadTask.Settle ? "Đoàn Định Cư" : task == SquadTask.Scout ? "Đội Trinh Sát" : "Đội " + BeeKingDefs.Nodes[targetNodeId].nameVi),
                homeColony = homeColonyId,
                currentNode = homeColonyId,
                targetNode = targetNodeId,
                routePath = path,
                routeIndex = 0,
                segmentProgress = 0f,
                segmentDistance = EdgeDistance(path[0], path[1], specialist == SpecialistId.Lua, useWestBypass),
                state = SquadState.MovingToTarget,
                task = task,
                cargoType = cargoType,
                workers = workers,
                scouts = scouts,
                guards = guards,
                venomSpitters = venomSpitters,
                armorTanks = armorTanks,
                windAssassins = windAssassins,
                pollenMages = pollenMages,
                youngQueens = includeYoungQueen ? 1 : 0,
                specialist = specialist,
                mutation = mutation,
                workersHp = workers * BeeKingDefs.Roles[BeeRole.Worker].maxHp,
                scoutsHp = scouts * BeeKingDefs.Roles[BeeRole.Scout].maxHp,
                guardsHp = guards * BeeKingDefs.Roles[BeeRole.Guard].maxHp,
                venomSpittersHp = venomSpitters * BeeKingDefs.Roles[BeeRole.VenomSpitter].maxHp,
                armorTanksHp = armorTanks * BeeKingDefs.Roles[BeeRole.ArmorTank].maxHp,
                windAssassinsHp = windAssassins * BeeKingDefs.Roles[BeeRole.WindAssassin].maxHp,
                pollenMagesHp = pollenMages * BeeKingDefs.Roles[BeeRole.PollenMage].maxHp,
                youngQueenHp = includeYoungQueen ? BeeKingDefs.Roles[BeeRole.YoungQueen].maxHp : 0,
                deliveryTransactionId = NewId("tx"),
                useDetour = specialist == SpecialistId.Lua,
                useWestBypass = useWestBypass,
                isAutoLoop = isAutoLoop
            };

            if (task == SquadTask.Settle)
            {
                col.nectar -= BeeKingDefs.SettleNectarCost;
                col.pollen -= BeeKingDefs.SettlePollenCost;
                col.wax -= BeeKingDefs.SettleWaxCost;
                sq.settleReserveNectar = BeeKingDefs.SettleNectarCost;
                sq.settleReservePollen = BeeKingDefs.SettlePollenCost;
                sq.settleReserveWax = BeeKingDefs.SettleWaxCost;
            }

            State.squads.Add(sq);
            OnAudioEvent?.Invoke("Dispatch");
            OnAudioEvent?.Invoke("Takeoff");
            Notify($"Đã điều {sq.nameVi} ({regTotal} ong)!");
            return null;
        }

        float EdgeDistance(NodeId a, NodeId b, bool allowDetour, bool westBypass)
        {
            float mapDist = Vector3.Distance(NodeWorldPos(a), NodeWorldPos(b));
            foreach (var e in BeeKingDefs.Edges)
            {
                if (e.isDetourRoute && !allowDetour) continue;
                if (e.isWestBypassRoute && !westBypass) continue;
                if (e.isBossEastRoute && westBypass) continue;
                if ((e.from == a && e.to == b) || (e.to == a && e.from == b)) return Mathf.Max(6f, mapDist);
            }
            return Mathf.Max(6f, mapDist);
        }

        public string RedirectSquad(string squadId, NodeId newTarget)
        {
            var sq = State.squads.Find(s => s.squadId == squadId);
            if (sq == null) return "Không tìm thấy đội.";
            if (sq.state == SquadState.WaitingOverflow)
            {
                var targetCol = GetColony(newTarget);
                if (targetCol == null) return "Chọn một tổ sở hữu còn hoạt động.";
                sq.homeColony = newTarget;
                sq.targetNode = newTarget;
                sq.routePath = FindRoute(sq.currentNode, newTarget, sq.useDetour, sq.useWestBypass, out _);
                if (sq.routePath == null || sq.routePath.Count < 2) sq.routePath = new List<NodeId> { sq.currentNode, newTarget };
                sq.routeIndex = 0; sq.segmentProgress = 0f;
                sq.segmentDistance = EdgeDistance(sq.routePath[0], sq.routePath[1], sq.useDetour, sq.useWestBypass);
                sq.state = SquadState.ReturningHome;
                OnAudioEvent?.Invoke("Turn");
                Notify($"Chuyển hàng sang {targetCol.nameVi}.");
                return null;
            }

            if (sq.state != SquadState.MovingToTarget && sq.state != SquadState.ReturningHome && sq.state != SquadState.ScoutingWatch) return "Đội không thể đổi hướng lúc này.";
            sq.durableWindUsedThisTrip = true;
            var newPath = FindRoute(sq.currentNode, newTarget, sq.useDetour, sq.useWestBypass, out _) ?? new List<NodeId> { sq.currentNode, newTarget };
            sq.targetNode = newTarget;
            sq.routePath = newPath;
            sq.routeIndex = 0; sq.segmentProgress = 0f;
            if (newPath.Count > 1) sq.segmentDistance = EdgeDistance(newPath[0], newPath[1], sq.useDetour, sq.useWestBypass);
            sq.state = SquadState.MovingToTarget;
            OnAudioEvent?.Invoke("Turn");
            return null;
        }

        public string RecallSquad(string squadId)
        {
            var sq = State.squads.Find(s => s.squadId == squadId);
            if (sq == null) return "Không tìm thấy đội.";
            if (sq.state == SquadState.ReturningHome)
            {
                float eta = EstimateRemainingFlightSeconds(sq);
                return $"Đội đang bay thẳng về tổ theo đường ngắn nhất (~{Mathf.CeilToInt(eta)}s).";
            }
            if (sq.state == SquadState.IdleAtHive) return "Đội đang ở trong tổ.";
            if (sq.state == SquadState.InCombat || sq.state == SquadState.Snared)
            {
                var activeBat = ActiveBattles.Find(b => !b.isFinished && (b.squadId == sq.squadId || (b.mapNode == sq.currentNode && b.homeColony == sq.homeColony && b.kind != BattleKind.InsideHiveDefense)));
                if (activeBat != null)
                {
                    Combat.TriggerRetreat(activeBat.battleId);
                    Notify("Đội đang rút lui khỏi giao tranh (chỉ quân sống sót mới về được)!");
                    return null;
                }
                sq.disengageLeft = BeeKingDefs.DisengageSeconds;
                sq.state = SquadState.Retreating;
                OnAudioEvent?.Invoke("Recall");
                Notify("Đội đang rút lui sau 2s!");
                return null;
            }
            StartReturnHome(sq);
            OnAudioEvent?.Invoke("Recall");
            return null;
        }

        void StartReturnHome(SquadData sq)
        {
            var home = GetColony(sq.homeColony) ?? MotherColony;
            sq.homeColony = home.colonyId;
            if (sq.currentNode == home.colonyId && sq.segmentProgress <= 0.05f)
            {
                if (ArriveAtHomeColony(sq)) State.squads.Remove(sq);
                return;
            }
            // If turning around mid-flight on a direct segment from home -> target, reverse the exact segment
            // so the squad turns around seamlessly in mid-air with proportional remaining travel time!
            if (sq.state == SquadState.MovingToTarget && sq.routePath != null && sq.routeIndex + 1 < sq.routePath.Count
                && sq.routePath[sq.routeIndex] == home.colonyId)
            {
                NodeId segEnd = sq.routePath[sq.routeIndex + 1];
                float p = Mathf.Clamp01(sq.segmentProgress);
                sq.routePath = new List<NodeId> { segEnd, home.colonyId };
                sq.routeIndex = 0;
                sq.currentNode = segEnd;
                sq.segmentDistance = EdgeDistance(segEnd, home.colonyId, sq.useDetour, sq.useWestBypass);
                sq.segmentProgress = Mathf.Clamp01(1f - p);
                sq.state = SquadState.ReturningHome;
                OnAudioEvent?.Invoke("Takeoff");
                return;
            }
            var path = FindRoute(sq.currentNode, home.colonyId, sq.useDetour, sq.useWestBypass, out _);
            if (path == null || path.Count < 2) path = new List<NodeId> { sq.currentNode, home.colonyId };
            sq.routePath = path; sq.routeIndex = 0; sq.segmentProgress = 0f;
            sq.segmentDistance = EdgeDistance(path[0], path[1], sq.useDetour, sq.useWestBypass);
            sq.state = SquadState.ReturningHome;
            OnAudioEvent?.Invoke("Takeoff");
        }

        public string ActivateShieldSquad(string squadId)
        {
            var sq = State.squads.Find(s => s.squadId == squadId);
            if (sq == null) return "Không tìm thấy đội.";
            if (sq.guards + sq.armorTanks <= 0) return "Cần ít nhất 1 Vệ Binh hoặc Thiết Giáp trong đội.";
            if (sq.shieldCooldown > 0f) return $"Che Đàn đang hồi ({Mathf.CeilToInt(sq.shieldCooldown)}s).";

            bool hasHoPhach = sq.specialist == SpecialistId.HoPhach;
            bool hasVib = sq.mutation == MutationId.VibrationWings;
            sq.shieldLeft = hasHoPhach ? 6f : 4f;
            sq.shieldCooldown = hasVib ? 24f : 18f;

            var activeBat = ActiveBattles.Find(b => !b.isFinished && b.squadId == sq.squadId);
            if (activeBat != null) Combat.TriggerBattleShield(activeBat.battleId, hasHoPhach);

            OnAudioEvent?.Invoke("ShieldOn");
            Notify("Đã kích hoạt Che Đàn!");
            return null;
        }

        public string DiscardOverflowCargo(string squadId)
        {
            var sq = State.squads.Find(s => s.squadId == squadId);
            if (sq == null || sq.state != SquadState.WaitingOverflow) return "Đội không có hàng dư chờ.";
            sq.cargoAmount = 0;
            FinalizeSquadHome(sq);
            State.squads.Remove(sq);
            Notify("Đã bỏ phần hàng dư và giải phóng đội.");
            return null;
        }

        public bool TryDepositCargo(NodeId colonyId, string transactionId, ResourceType res, int requestedAmount, out int deposited, out int remaining)
        {
            deposited = 0;
            remaining = requestedAmount;
            if (State.claimedTransactionIds.Contains(transactionId)) { remaining = 0; return false; }

            if (colonyId == NodeId.SharedDepot)
            {
                State.claimedTransactionIds.Add(transactionId);
                State.c6SharedNectar += requestedAmount;
                deposited = requestedAmount; remaining = 0;
                OnAudioEvent?.Invoke("SharedDelivery");
                return true;
            }
            if (colonyId == NodeId.AllyHive)
            {
                State.claimedTransactionIds.Add(transactionId);
                if (res == ResourceType.Pollen && requestedAmount >= 6) { State.c5AllyPollenParcels++; OnAudioEvent?.Invoke("AllyParcel"); }
                deposited = requestedAmount; remaining = 0;
                return true;
            }

            var col = GetColony(colonyId);
            if (col == null || col.blockadeLeft > 0f) return false;
            int cap = res == ResourceType.Nectar ? col.NectarCap : res == ResourceType.Pollen ? col.PollenCap : col.WaxCap;
            int cur = res == ResourceType.Nectar ? col.nectar : res == ResourceType.Pollen ? col.pollen : col.wax;
            deposited = Mathf.Min(Mathf.Max(0, cap - cur), requestedAmount);
            remaining = requestedAmount - deposited;

            if (deposited > 0)
            {
                if (res == ResourceType.Nectar)
                {
                    col.nectar += deposited;
                    State.totalNectarDelivered += deposited;
                    if (State.chapter == 1) State.c1NectarDelivered += deposited;
                    if (!col.isMotherHive && State.chapter == 4) State.c4SubColonyNectar += deposited;
                    OnAudioEvent?.Invoke("NectarDeposit");
                }
                else if (res == ResourceType.Pollen) { col.pollen += deposited; if (State.chapter == 2) State.c2PollenDelivered += deposited; OnAudioEvent?.Invoke("PollenDeposit"); }
                else { col.wax += deposited; OnAudioEvent?.Invoke("WaxDeposit"); }
            }
            if (remaining == 0) State.claimedTransactionIds.Add(transactionId);
            return true;
        }

        public SwarmBattle LaunchStrongholdAssault(NodeId targetNode, SquadData sq)
        {
            var n = GetNode(targetNode);
            var col = GetColony(sq?.homeColony ?? NodeId.MotherHive) ?? MotherColony;
            if (n == null || !n.strongholdActive) return null;
            if (sq != null)
            {
                sq.currentNode = targetNode;
                sq.targetNode = targetNode;
                sq.segmentProgress = 0f;
                sq.state = SquadState.InCombat;
            }
            bool isSandbox = BeeKingDefs.IsSandboxMode(State.mode);
            var nDef = BeeKingDefs.Nodes[targetNode];
            var chDef = BeeKingDefs.GetChapterDef(State.chapter);
            bool spawnBoss = isSandbox
                ? nDef.hasBossGuardian
                : (State.chapterBossSpawned && targetNode == chDef.finalBossNode) || n.miniBossPresent;
            ThreatType bossType = isSandbox
                ? nDef.bossGuardianType
                : (n.miniBossPresent ? n.miniBossType : chDef.finalBossType);
            var battle = Combat.StartBattle(BattleKind.TerritorySiege, targetNode, col.colonyId, sq, null, col, true, isSandbox, State.chapter, spawnBoss, bossType, null, n.strongholdTierIndex, n.strongholdGrownGarrison);
            ApplyBlessingsToBattle(battle);
            OnBattleStarted?.Invoke(battle);
            return battle;
        }

        public int EstimateStrongholdGarrisonCount(NodeRuntimeData n)
        {
            if (n == null || !n.strongholdActive) return 0;
            bool isSandbox = BeeKingDefs.IsSandboxMode(State.mode);
            var nDef = BeeKingDefs.Nodes[n.id];
            var chDef = BeeKingDefs.GetChapterDef(State.chapter);
            int reg = isSandbox ? Mathf.Max(1, nDef.chapterRegion) : Mathf.Clamp(State.chapter, 1, 6);
            bool isBossLair = isSandbox ? nDef.hasBossGuardian : ((State.chapterBossSpawned && n.id == chDef.finalBossNode) || (n.miniBossPresent && !n.isRoamingMiniBoss));
            if (isBossLair)
                return Mathf.Clamp(10 + (reg - 1) + Mathf.Min(3, n.strongholdGrownGarrison), 10, 15);
            return Mathf.Clamp(4 + (reg - 1) + n.strongholdTierIndex * 2 + n.strongholdGrownGarrison, 4, 18);
        }

        public int GetStrongholdDisplayLevel(NodeRuntimeData n)
        {
            if (n == null || !n.strongholdActive) return 0;
            bool isSandbox = BeeKingDefs.IsSandboxMode(State.mode);
            var nDef = BeeKingDefs.Nodes[n.id];
            if (isSandbox)
                return Mathf.Clamp(nDef.chapterRegion, 1, 6);
            var chDef = BeeKingDefs.GetChapterDef(State.chapter);
            bool isBossLair = (State.chapterBossSpawned && n.id == chDef.finalBossNode) || (n.miniBossPresent && !n.isRoamingMiniBoss);
            if (isBossLair)
                return Mathf.Clamp(1 + Mathf.Max(n.strongholdTierIndex, chDef.requiredStrongholds != null ? chDef.requiredStrongholds.Length : 3), 2, 6);
            return Mathf.Clamp(1 + n.strongholdTierIndex, 1, 6);
        }

        public int EstimateStrongholdPower(NodeRuntimeData n)
        {
            if (n == null || !n.strongholdActive) return 0;
            int guards = EstimateStrongholdGarrisonCount(n);
            int lv = GetStrongholdDisplayLevel(n);
            bool isSandbox = BeeKingDefs.IsSandboxMode(State.mode);
            var nDef = BeeKingDefs.Nodes[n.id];
            var chDef = BeeKingDefs.GetChapterDef(State.chapter);
            bool isBossLair = isSandbox ? nDef.hasBossGuardian : ((State.chapterBossSpawned && n.id == chDef.finalBossNode) || (n.miniBossPresent && !n.isRoamingMiniBoss));
            int power = guards * (18 + lv * 5) + Mathf.RoundToInt(n.strongholdHp * 0.45f) + (isBossLair ? 140 : 0);
            return Mathf.Max(60, power);
        }

        public int EstimateSquadPower(ColonyData col, int guards, int spitters, int tanks, int assassins, int mages)
        {
            float techMul = col != null ? (col.CombatAttackMultiplier * 0.55f + col.CombatHpMultiplier * 0.45f) : 1f;
            float raw = guards * 28f + spitters * 32f + tanks * 46f + assassins * 38f + mages * 36f;
            return Mathf.RoundToInt(raw * techMul);
        }

        public string GetStrongholdDifficultyTag(NodeRuntimeData n, ColonyData col)
        {
            int shPow = EstimateStrongholdPower(n);
            int myPow = col != null
                ? EstimateSquadPower(col, FreeGuards(col), FreeVenomSpitters(col), FreeArmorTanks(col), FreeWindAssassins(col), FreePollenMages(col))
                : 0;
            if (myPow >= shPow * 1.15f) return "Yếu";
            if (myPow >= shPow * 0.80f) return "Vừa";
            if (myPow >= shPow * 0.50f) return "Mạnh";
            return "Rất Mạnh";
        }

        public SwarmBattle LaunchSkirmishAtNode(NodeId targetNode, SquadData sq, ThreatData th)
        {
            var col = GetColony(sq?.homeColony ?? NodeId.MotherHive) ?? MotherColony;
            if (sq != null)
            {
                sq.currentNode = targetNode;
                sq.targetNode = targetNode;
                sq.segmentProgress = 0f;
                sq.state = SquadState.InCombat;
            }
            var battle = Combat.StartBattle(BattleKind.WildForestSkirmish, targetNode, col.colonyId, sq, th, col, false, BeeKingDefs.IsSandboxMode(State.mode), State.chapter);
            ApplyBlessingsToBattle(battle);
            OnBattleStarted?.Invoke(battle);
            return battle;
        }

        // Inter-Colony Home-Defense Aid: LENDS ALL (or up to maxTransfer) real living combat bees from Colony A
        // as a REAL FLYING SQUAD along the shortest path to Colony B's active InsideHiveDefense (NO instant teleport!).
        // Ownership NEVER transfers — surviving defenders AUTOMATICALLY return to their home Sub-Colony once the defense ends!
        public string SendInterColonyReinforcements(NodeId fromColonyId, NodeId toColonyId, int maxTransfer = int.MaxValue)
        {
            if (fromColonyId == toColonyId) return "Chọn tổ khác để gửi quân chi viện.";
            var fromCol = GetColony(fromColonyId);
            var toCol = GetColony(toColonyId);
            if (fromCol == null || !fromCol.isOwned || toCol == null || !toCol.isOwned)
                return "Cả hai tổ phải đang hoạt động.";

            var targetHiveBat = ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == toCol.colonyId);
            if (targetHiveBat == null)
                return !fromCol.isMotherHive
                    ? "Quân Tổ Con chỉ xuất chi viện khi Tổ đang bị tấn công (và sẽ tự trở về Tổ Con sau trận)!"
                    : $"{toCol.nameVi} hiện không bị tấn công nên chưa cần chi viện thủ tổ.";

            int availTotal = FreeTotalCombatBees(fromCol);
            if (availTotal <= 0)
                return $"{fromCol.nameVi} hiện không còn quân chiến đấu rảnh để chi viện!";

            int remaining = Mathf.Max(1, maxTransfer);
            int takeTanks = Mathf.Min(FreeArmorTanks(fromCol), remaining); remaining -= takeTanks;
            int takeGuards = Mathf.Min(FreeGuards(fromCol), remaining); remaining -= takeGuards;
            int takeAssassins = Mathf.Min(FreeWindAssassins(fromCol), remaining); remaining -= takeAssassins;
            int takeSpitters = Mathf.Min(FreeVenomSpitters(fromCol), remaining); remaining -= takeSpitters;
            int takeMages = Mathf.Min(FreePollenMages(fromCol), remaining);
            int totalSend = takeTanks + takeGuards + takeAssassins + takeSpitters + takeMages;
            if (totalSend <= 0) return $"{fromCol.nameVi} không có quân rảnh để chi viện!";

            DispatchFlyingReinforcementSquad(fromCol, toCol.colonyId,
                takeGuards, takeSpitters, takeTanks, takeAssassins, takeMages,
                true, $"Chi Viện {fromCol.nameVi} -> {toCol.nameVi}", out float eta);
            OnAudioEvent?.Invoke("Reinforce");
            Notify($"CHI VIỆN THỦ NHÀ: +{totalSend} chiến binh từ {fromCol.nameVi} đang bay sang {toCol.nameVi} (~{Mathf.CeilToInt(eta)}s tới nơi, tự về sau trận)!");
            return null;
        }

        /// <summary>
        /// 1-Tap Quick Settle: automatically drafts 1 Young Queen + 2 Workers + 1 Scout + 1 Guard (or combat bee) + 10M + 6P + 6S
        /// to send from Mother Hive's YoungQueenChamber (or liberated Hollow) to found an autonomous 1-tier Sub-Colony!
        /// </summary>
        public string QuickSettleSubColony(NodeId fromColonyId, NodeId targetHollow)
        {
            var col = GetColony(fromColonyId) ?? MotherColony;
            if (col == null) return "Không tìm thấy tổ xuất phát.";
            var hollowNode = GetNode(targetHollow);
            if (hollowNode == null || BeeKingDefs.Nodes[targetHollow].type != NodeType.EmptyHollow)
                return "Chỉ có thể gửi đoàn lập Tổ Con tới Hốc Cây trống.";
            if (hollowNode.isOwned) return "Hốc này đã là tổ của bạn.";
            if (!hollowNode.discovered) return "Cần cử Trinh Sát mở sương Hốc Cây này trước!";
            if (hollowNode.strongholdActive) return "Hốc này đang bị kẻ địch chiếm giữ — hãy đánh chiếm trước rồi mới gửi đoàn lập Tổ Con!";

            if (FreeYoungQueens(col) < 1) return "Cần ấp sẵn 1 Chúa Non tại [Buồng Chúa Non] trước!";
            if (FreeWorkers(col) < BeeKingDefs.SettleMinWorkers) return $"Cần ít nhất {BeeKingDefs.SettleMinWorkers} Ong Thợ rảnh tại {col.nameVi}!";
            if (FreeScouts(col) < BeeKingDefs.SettleMinScouts) return $"Cần ít nhất {BeeKingDefs.SettleMinScouts} Ong Trinh Sát rảnh tại {col.nameVi}!";

            int g = 0, v = 0, t = 0, a = 0, m = 0;
            if (FreeGuards(col) > 0) g = 1;
            else if (FreeVenomSpitters(col) > 0) v = 1;
            else if (FreeArmorTanks(col) > 0) t = 1;
            else if (FreeWindAssassins(col) > 0) a = 1;
            else if (FreePollenMages(col) > 0) m = 1;
            else return $"Cần ít nhất {BeeKingDefs.SettleMinGuards} Ong Vệ Binh (hoặc chiến binh) rảnh tại {col.nameVi}!";

            if (col.nectar < BeeKingDefs.SettleNectarCost || col.pollen < BeeKingDefs.SettlePollenCost || col.wax < BeeKingDefs.SettleWaxCost)
                return $"Cần {BeeKingDefs.SettleNectarCost} Mật + {BeeKingDefs.SettlePollenCost} Phấn + {BeeKingDefs.SettleWaxCost} Sáp để Tổ Con tự phát triển!";

            return DispatchSquad(col.colonyId, targetHollow, SquadTask.Settle, ResourceType.Nectar,
                BeeKingDefs.SettleMinWorkers, BeeKingDefs.SettleMinScouts, g, true, SpecialistId.None, MutationId.None, false, false,
                "Đoàn Tách Đàn", v, t, a, m);
        }

        /// <summary>
        /// Shares 50% of available Nectar, Pollen & Wax from source colony into destination colony in 1 tap.
        /// </summary>
        public string ShareResourcesBetweenColonies(NodeId fromColonyId, NodeId toColonyId)
        {
            if (fromColonyId == toColonyId) return "Chọn tổ khác để chia sẻ tài nguyên.";
            var src = GetColony(fromColonyId);
            var dst = GetColony(toColonyId);
            if (src == null || !src.isOwned || dst == null || !dst.isOwned)
                return "Cả hai tổ phải đang hoạt động.";

            int sendN = Mathf.Min(Mathf.Max(0, src.nectar / 2), Mathf.Max(0, dst.NectarCap - dst.nectar));
            int sendP = Mathf.Min(Mathf.Max(0, src.pollen / 2), Mathf.Max(0, dst.PollenCap - dst.pollen));
            int sendW = Mathf.Min(Mathf.Max(0, src.wax / 2), Mathf.Max(0, dst.WaxCap - dst.wax));
            if (sendN + sendP + sendW <= 0)
                return $"{src.nameVi} chưa có tài nguyên dư hoặc kho {dst.nameVi} đã đầy!";

            src.nectar -= sendN; dst.nectar += sendN;
            src.pollen -= sendP; dst.pollen += sendP;
            src.wax -= sendW; dst.wax += sendW;
            State.telemetry.subColonyManaged++;
            if (!src.isMotherHive)
            {
                src.totalSharedNectar += sendN;
                src.totalSharedPollen += sendP;
                src.totalSharedWax += sendW;
                if (State.chapter == 4) State.c4SubColonyNectar += sendN;
            }
            OnAudioEvent?.Invoke("NectarDeposit");
            Notify($"CHIA SẺ KHO: {src.nameVi} -> {dst.nameVi} (+{sendN}M +{sendP}P +{sendW}S)!");
            OnStateChanged?.Invoke();
            return null;
        }

        public int CountFreeSubColonyCombatBees(NodeId excludeColonyId)
        {
            int sum = 0;
            if (State?.colonies == null) return 0;
            foreach (var c in State.colonies)
                if (c != null && c.isOwned && c.colonyId != excludeColonyId && c.hiveHp > 0)
                    sum += FreeTotalCombatBees(c);
            return sum;
        }

        /// <summary>
        /// 1-Tap Home-Defense Mobilization: lends free combat soldiers from ALL other owned colonies straight into targetColonyId's active InsideHiveDefense!
        /// Survivors automatically return to their own Sub-Colonies when defense ends. Blocked when no home defense is active (cannot be used to attack).
        /// </summary>
        public string MobilizeAllSubColonyArmiesTo(NodeId targetColonyId, int maxPerColony = int.MaxValue)
        {
            var dst = GetColony(targetColonyId);
            if (dst == null || !dst.isOwned) return "Không tìm thấy tổ tiếp nhận.";
            var targetHiveBat = ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == targetColonyId);
            if (targetHiveBat == null)
                return "Quân Tổ Con chỉ hỗ trợ phòng thủ khi Tổ đang bị tấn công — không mang đi đánh được!";

            int totalLent = 0;
            foreach (var src in State.colonies)
            {
                if (src == null || !src.isOwned || src.colonyId == targetColonyId || src.hiveHp <= 0) continue;
                int before = FreeTotalCombatBees(src);
                if (before <= 0) continue;
                if (SendInterColonyReinforcements(src.colonyId, targetColonyId, maxPerColony) == null)
                    totalLent += Mathf.Max(0, before - FreeTotalCombatBees(src));
            }
            if (totalLent <= 0) return "Các Tổ Con hiện chưa có quân chiến đấu rảnh để chi viện thủ nhà!";
            Notify($"CHI VIỆN THỦ NHÀ: +{totalLent} chiến binh từ các Tổ Con đang bay thẳng tới hỗ trợ {dst.nameVi} (sẽ tự trở về sau trận)!");
            OnStateChanged?.Invoke();
            return null;
        }

        /// <summary>
        /// Sub-Colony soldiers may ONLY lend aid to InsideHiveDefense (and auto-return home after battle) — NEVER join away attacks!
        /// </summary>
        public string SendSisterColonyBattleReinforcements(string battleId, NodeId fromColonyId, int maxTransfer = int.MaxValue)
        {
            var bat = ActiveBattles.Find(b => !b.isFinished && b.battleId == battleId);
            var fromCol = GetColony(fromColonyId);
            if (bat == null) return "Trận chiến đã kết thúc.";
            if (fromCol == null || !fromCol.isOwned) return "Tổ chi viện không khả dụng.";
            if (bat.kind != BattleKind.InsideHiveDefense)
                return "Quân Tổ Con chỉ dùng để hỗ trợ thủ nhà — không thể chi viện đi đánh ngoài!";
            return SendInterColonyReinforcements(fromColonyId, bat.homeColony, maxTransfer);
        }

        public static WaveHazardType RollWaveHazard(int waveNumber, int deterministicSeed = 0)
        {
            if (waveNumber <= 1) return WaveHazardType.None;
            // Milestone Boss/Card waves (Wave 5, 10, 15, 20...) ALWAYS roll a tactical Wave Hazard!
            bool guaranteed = (waveNumber % 5 == 0);
            System.Random rng = deterministicSeed != 0 ? new System.Random(deterministicSeed ^ (waveNumber * 104729)) : null;
            double roll = rng != null ? rng.NextDouble() : UnityEngine.Random.value;
            if (!guaranteed && (waveNumber < 3 || roll > 0.38))
                return WaveHazardType.None;
            WaveHazardType[] pool = { WaveHazardType.ToxicFog, WaveHazardType.WebStorm, WaveHazardType.BloodMoon, WaveHazardType.IronCarapace, WaveHazardType.AcidRain };
            int idx = rng != null ? rng.Next(0, pool.Length) : UnityEngine.Random.Range(0, pool.Length);
            return pool[idx];
        }

        public SwarmBattle LaunchEndlessWave(bool earlyCallBonus = false)
        {
            if (State == null || !BeeKingDefs.IsEndlessMode(State.mode) || State.endlessGameOver) return null;
            var existing = ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense);
            if (existing != null) return existing;

            var owned = State.colonies.Where(c => c != null && c.isOwned && c.hiveHp > 0).ToList();
            if (owned.Count == 0) { State.endlessGameOver = true; OnEndlessGameOver?.Invoke(); return null; }

            State.endlessWave++;
            int w = State.endlessWave;
            State.endlessWaveActive = true;
            State.endlessWaveCountdown = 0f;
            int seed = State.isDailyRun ? State.dailySeed : 0;
            State.activeWaveHazard = (w == 1) ? WaveHazardType.None : (State.nextWaveHazard != WaveHazardType.None ? State.nextWaveHazard : RollWaveHazard(w, seed));
            State.nextWaveHazard = RollWaveHazard(w + 1, seed);

            if (earlyCallBonus && MotherColony != null)
                MotherColony.nectar = Mathf.Min(MotherColony.NectarCap, MotherColony.nectar + 6);

            // Boss waves (5, 10, 15...) hit MotherHive (or first living hive) so sister hives can send reinforcements;
            // non-Boss waves rotate across all owned colonies so splitting off sub-colonies creates real multi-hive defense!
            ColonyData targetCol = (w % 5 == 0)
                ? (owned.Find(c => c.isMotherHive) ?? owned[0])
                : owned[(w - 1) % owned.Count];

            var availHome = new HomeDefenderCounts
            {
                workers = FreeWorkers(targetCol),
                guards = FreeGuards(targetCol),
                spitters = FreeVenomSpitters(targetCol),
                tanks = FreeArmorTanks(targetCol),
                assassins = FreeWindAssassins(targetCol),
                mages = FreePollenMages(targetCol)
            };
            var bat = Combat.StartBattle(BattleKind.InsideHiveDefense, targetCol.colonyId, targetCol.colonyId, null, null, targetCol, false, false, Mathf.Clamp(1 + w / 3, 1, 6), false, ThreatType.AntQueenBoss, availHome, 0, 0, true, w, State.activeWaveHazard);
            ApplyBlessingsToBattle(bat);
            OnBattleStarted?.Invoke(bat);
            string hazNote = State.activeWaveHazard != WaveHazardType.None ? $" · Biến số: {BeeKingDefs.WaveHazards[State.activeWaveHazard].nameVi}!" : "";
            Notify($"WAVE {w}{(w % 5 == 0 ? " (BOSS!)" : "")} TẤN CÔNG {targetCol.nameVi.ToUpper()}{hazNote}");
            OnStateChanged?.Invoke();
            return bat;
        }

        public SwarmBattle LaunchInsideHiveDefense(NodeId colonyId, ThreatData th)
        {
            var col = GetColony(colonyId) ?? MotherColony;
            var availHome = new HomeDefenderCounts
            {
                workers = FreeWorkers(col),
                guards = FreeGuards(col),
                spitters = FreeVenomSpitters(col),
                tanks = FreeArmorTanks(col),
                assassins = FreeWindAssassins(col),
                mages = FreePollenMages(col)
            };
            var battle = Combat.StartBattle(BattleKind.InsideHiveDefense, colonyId, colonyId, null, th, col, false, BeeKingDefs.IsSandboxMode(State.mode), State.chapter, false, ThreatType.AntQueenBoss, availHome);
            ApplyBlessingsToBattle(battle);
            OnBattleStarted?.Invoke(battle);
            Notify($"CẢNH BÁO: Kẻ địch đột nhập {col.nameVi} định trộm ấu trùng!");
            return battle;
        }

        void HandleSwarmBattleEnded(SwarmBattle b)
        {
            var col = GetColony(b.homeColony) ?? MotherColony;

            // 1. Sync Hive Core HP if this was an Inside-Hive Defense
            if (b.kind == BattleKind.InsideHiveDefense && col != null)
            {
                var core = b.units.FirstOrDefault(u => u.isHiveCore);
                if (core != null)
                    col.hiveHp = Mathf.Clamp(Mathf.RoundToInt(core.hp), 0, col.HiveMaxHp);
            }

            // 2. Permanent Casualties: dead bees vanish from their EXACT owning ColonyData (Home OR Lent Sub-Colony)!
            static void DeductColonyFallen(ColonyData targetCol, Dictionary<BeeRole, int> map)
            {
                if (targetCol == null || map == null) return;
                foreach (var kv in map)
                {
                    if (kv.Value <= 0) continue;
                    switch (kv.Key)
                    {
                        case BeeRole.Worker: targetCol.workers = Mathf.Max(0, targetCol.workers - kv.Value); break;
                        case BeeRole.Scout: targetCol.scouts = Mathf.Max(0, targetCol.scouts - kv.Value); break;
                        case BeeRole.Guard: targetCol.guards = Mathf.Max(0, targetCol.guards - kv.Value); break;
                        case BeeRole.VenomSpitter: targetCol.venomSpitters = Mathf.Max(0, targetCol.venomSpitters - kv.Value); break;
                        case BeeRole.ArmorTank: targetCol.armorTanks = Mathf.Max(0, targetCol.armorTanks - kv.Value); break;
                        case BeeRole.WindAssassin: targetCol.windAssassins = Mathf.Max(0, targetCol.windAssassins - kv.Value); break;
                        case BeeRole.PollenMage: targetCol.pollenMages = Mathf.Max(0, targetCol.pollenMages - kv.Value); break;
                    }
                }
            }
            if (b.fallenByColony != null && b.fallenByColony.Count > 0)
            {
                foreach (var colKv in b.fallenByColony)
                    DeductColonyFallen(GetColony(colKv.Key) ?? col, colKv.Value);
            }
            else if (col != null && b.fallenByRole != null)
            {
                DeductColonyFallen(col, b.fallenByRole);
            }

            // 3. Victory state updates + Pending Loot (claimed via BattleResultModal button!)
            b.lootClaimed = false;
            b.rewardNectar = b.rewardPollen = b.rewardWax = b.rewardMarks = 0;

            if (b.playerWon)
            {
                State.telemetry.battlesWon++;
                if (col != null && (b.isEndlessWave || b.kind == BattleKind.TerritorySiege) && BeeKingDefs.IsSynergyActive(State.activeBlessings, BlessingSynergySet.BloomSwarmSet))
                {
                    col.pendingLarvae = Mathf.Min(14, col.pendingLarvae + 1);
                    col.nectar = Mathf.Min(col.NectarCap, col.nectar + 4);
                }
                if (b.kind == BattleKind.InsideHiveDefense && col != null)
                {
                    if (b.rescuedLarvae > 0) col.pendingLarvae += b.rescuedLarvae;
                    foreach (var th in State.threats)
                        if (th.isActive && th.targetColony == col.colonyId && (th.type == ThreatType.AntRaider || th.type == ThreatType.HiveLarvaRaider || th.type == ThreatType.WaxBorer))
                            th.isActive = false;
                    foreach (var cell in col.EnumerateAllCells()) cell.hasWaxBorer = false;
                    if (b.isEndlessWave)
                    {
                        int w = Mathf.Max(1, b.endlessWaveNumber);
                        State.endlessWaveActive = false;
                        State.endlessWaveCountdown = 26f;
                        State.endlessEnemiesDefeated += b.units.Count(u => !u.isPlayer);
                        bool isBossWave = w % 5 == 0;
                        if (isBossWave) State.endlessBossesDefeated++;
                        int milestone = Mathf.Min(6, (w - 1) / 5);
                        b.rewardNectar = 8 + milestone * 3 + (isBossWave ? 4 : 0);
                        b.rewardPollen = 5 + milestone * 2 + (isBossWave ? 3 : 0);
                        b.rewardWax = 3 + milestone + (isBossWave ? 2 : 0);
                        b.rewardMarks = (isBossWave ? 2 : (w % 3 == 0 ? 1 : 0)) + (b.waveHazard == WaveHazardType.BloodMoon ? 1 : 0);
                        // Milestone waves (5, 10, 15, 20...) grant a Roguelike Blessing card (up to all 9 cards; if all 9 owned, heal Hive Core +35 HP + 2 extra Marks!)
                        if (isBossWave)
                        {
                            if (CanGainMoreBlessings) b.grantsBlessingDraft = true;
                            else
                            {
                                col.hiveHp = Mathf.Min(col.HiveMaxHp, col.hiveHp + 35);
                                b.rewardMarks += 2;
                            }
                        }
                        OnAudioEvent?.Invoke(isBossWave ? "ChapterClear" : "UI_Reward");
                        Notify(isBossWave
                            ? $"THỦ THÀNH CÔNG WAVE {w} (BOSS)!{(b.grantsBlessingDraft ? " Mở chọn Thẻ Phước Lành Phấn Hoa!" : " +35 HP Lõi Tổ & +2 Dấu thưởng thêm!")}"
                            : $"VƯỢT QUA WAVE {w}! Chuẩn bị đội hình & tách đàn trước Wave {w + 1}!");
                    }
                    else
                    {
                        int chMilestone = Mathf.Max(0, (State.chapter - 1) / 2);
                        b.rewardNectar = 6 + chMilestone * 2; b.rewardPollen = 4 + chMilestone; b.rewardWax = 2 + (chMilestone > 0 ? 1 : 0); b.rewardMarks = 0;
                        Notify("CHIẾN THẮNG! Đã tiêu diệt toàn bộ kẻ đột nhập trong tổ — bấm nhận chiến lợi phẩm!");
                    }
                }
                else if (b.kind == BattleKind.TerritorySiege)
                {
                    var node = GetNode(b.mapNode);
                    if (node != null && node.strongholdActive)
                    {
                        node.strongholdActive = false;
                        node.strongholdHp = 0;
                        node.miniBossPresent = false;
                        node.discovered = true;
                        node.heldByRival = false;
                        node.contested = false;
                        node.silkActive = false;
                        if (State.purifiedNodes == null) State.purifiedNodes = new List<NodeId>();
                        if (!State.purifiedNodes.Contains(b.mapNode)) State.purifiedNodes.Add(b.mapNode);
                        State.telemetry.strongholdsConquered++;
                        var def = BeeKingDefs.Nodes[b.mapNode];
                        b.rewardNectar = def.rewardNectar;
                        b.rewardPollen = def.rewardPollen;
                        b.rewardWax = def.rewardWax;
                        b.rewardMarks = Mathf.Max(1, def.rewardMarks);
                        b.grantsBlessingDraft = CanGainMoreBlessings;
                        OnNodePurified?.Invoke(b.mapNode);
                        OnAudioEvent?.Invoke("ChapterClear");
                        Notify($"THANH TẨY THÀNH CÔNG! {def.strongholdNameVi} đã bừng nở hoa xanh trở lại!");
                    }
                }
                else
                {
                    var node = GetNode(b.mapNode);
                    if (node != null && node.miniBossPresent)
                    {
                        node.miniBossPresent = false;
                        State.telemetry.miniBossesDefeated++;
                        b.wasMiniBossVictory = true;
                        b.rewardNectar = 7; b.rewardPollen = 5; b.rewardWax = 3; b.rewardMarks = 1;
                        // STRICT RULE: ONLY the FIRST Mini-Boss of each chapter/map drops a Roguelike Blessing card (within 4-5 map cap)!
                        if (!State.chapterFirstMiniBossBlessingDropped && CanGainMoreBlessings)
                        {
                            State.chapterFirstMiniBossBlessingDropped = true;
                            b.grantsBlessingDraft = true;
                        }
                        OnAudioEvent?.Invoke("UI_Reward");
                        Notify(b.grantsBlessingDraft
                            ? "HẠ BOSS PHỤ ĐẦU TIÊN! Mở bảng nhận thưởng & chọn thẻ Phước Lành Phấn Hoa!"
                            : "HẠ BOSS PHỤ! Mở bảng chiến thắng để nhận chiến lợi phẩm (+1 Dấu)!");
                    }
                    else
                    {
                        b.rewardNectar = 4; b.rewardPollen = 3; b.rewardWax = 1; b.rewardMarks = 0;
                        Notify("CHIẾN THẮNG GIAO TRANH! Bấm nhận chiến lợi phẩm!");
                    }
                    if (!string.IsNullOrEmpty(b.threatId))
                    {
                        var th = State.threats.Find(x => x.threatId == b.threatId);
                        if (th != null) th.isActive = false;
                    }
                }
            }
            else
            {
                if (b.hiveDestroyed)
                {
                    OnAudioEvent?.Invoke("Exhausted");
                    if (b.isEndlessWave && col != null)
                    {
                        State.endlessWaveActive = false;
                        col.isOwned = false;
                        col.hiveHp = 0;
                        var n = GetNode(col.colonyId);
                        if (n != null) n.isOwned = false;
                        if (!State.colonies.Any(c => c != null && c.isOwned && c.hiveHp > 0))
                        {
                            State.endlessGameOver = true;
                            Notify($"KẾT THÚC SINH TỒN TẠI WAVE {b.endlessWaveNumber}! Toàn bộ tổ ong đã thất thủ!");
                            OnEndlessGameOver?.Invoke();
                        }
                        else
                        {
                            State.endlessWaveCountdown = 24f;
                            Notify($"{col.nameVi} đã thất thủ — nhưng tổ chị em vẫn trụ vững! Hãy tiếp tục chiến đấu!");
                        }
                    }
                    else
                    {
                        Notify($"THẤT BẠI! Lõi Tổ {col?.nameVi} đã bị phá hủy hoàn toàn!");
                    }
                }
                else if (b.larvaeStolenDefeat)
                {
                    OnAudioEvent?.Invoke("AntSteal");
                    int lost = Mathf.Max(b.larvaeLostEscaped, b.stolenLarvaePending - b.rescuedLarvae);
                    Notify($"THẤT BẠI! Địch đã cướp mất {lost} ấu trùng & gây tổn thất {b.totalFallen} ong!");
                }
                else if (b.wasRetreat)
                {
                    Notify($"ĐÃ RÚT LUI! {b.totalSurvivors} ong sống sót đang về tổ ({b.totalWoundedSurvivors} bị thương vào Buồng Trị Thương).");
                }
                else
                {
                    Notify($"THẤT BẠI! Toàn bộ {b.totalFallen} ong xuất trận đã hy sinh và cần tuyển lại quân mới!");
                }
            }

            // 4. Update returning squad composition FIRST (only living bees fly home; wiped squads are removed cleanly)
            bool squadFlyingHome = false;
            if (!string.IsNullOrEmpty(b.squadId))
            {
                var sq = State.squads.Find(s => s.squadId == b.squadId);
                if (sq != null)
                {
                    sq.guards = b.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0f && u.beeRole == BeeRole.Guard);
                    sq.venomSpitters = b.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0f && u.beeRole == BeeRole.VenomSpitter);
                    sq.armorTanks = b.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0f && u.beeRole == BeeRole.ArmorTank);
                    sq.windAssassins = b.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0f && u.beeRole == BeeRole.WindAssassin);
                    sq.pollenMages = b.units.Count(u => u.isPlayer && !u.isStructure && !u.isDying && u.hp > 0f && u.beeRole == BeeRole.PollenMage);
                    sq.guardsHp = Mathf.Max(0, Mathf.RoundToInt(b.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.Guard).Sum(u => u.hp)));
                    sq.venomSpittersHp = Mathf.Max(0, Mathf.RoundToInt(b.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.VenomSpitter).Sum(u => u.hp)));
                    sq.armorTanksHp = Mathf.Max(0, Mathf.RoundToInt(b.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.ArmorTank).Sum(u => u.hp)));
                    sq.windAssassinsHp = Mathf.Max(0, Mathf.RoundToInt(b.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.WindAssassin).Sum(u => u.hp)));
                    sq.pollenMagesHp = Mathf.Max(0, Mathf.RoundToInt(b.units.Where(u => u.isPlayer && !u.isStructure && !u.isDying && u.beeRole == BeeRole.PollenMage).Sum(u => u.hp)));
                    if (sq.unitHps == null) sq.unitHps = new List<WoundedBeeData>();
                    sq.unitHps.Clear();
                    foreach (var u in b.units)
                    {
                        if (!u.isPlayer || u.isStructure || u.isDying || u.hp <= 0) continue;
                        sq.unitHps.Add(new WoundedBeeData { role = u.beeRole, hp = u.hp, maxHp = u.maxHp });
                    }

                    // Clean up any secondary squads merged into this same away battle (their survivors were consolidated onto sq)
                    foreach (var extraSq in State.squads.Where(s => s != sq && s.homeColony == b.homeColony && s.state == SquadState.InCombat && s.currentNode == b.mapNode).ToList())
                    {
                        FinalizeSquadHome(extraSq);
                        State.squads.Remove(extraSq);
                    }

                    if (sq.TotalRegularCount + sq.youngQueens <= 0)
                    {
                        State.squads.Remove(sq);
                    }
                    else
                    {
                        sq.currentNode = b.mapNode;
                        sq.segmentProgress = 0f;
                        StartReturnHome(sq);
                        squadFlyingHome = State.squads.Contains(sq);
                    }
                }
            }

            // 5. Wounded survivors enter HealingChamber ONLY when they are actually AT HOME (InsideHiveDefense or orphaned battle).
            //    Lent Sub-Colony defense reinforcements automatically return home to their origin Sub-Colony (wounded lent bees enter their own Sub-Colony's HealingChamber)!
            if (col != null && (b.kind == BattleKind.InsideHiveDefense || (!squadFlyingHome && !b.silentEmergencyRecall)))
            {
                if (col.woundedBees == null) col.woundedBees = new List<WoundedBeeData>();
                if (b.kind == BattleKind.InsideHiveDefense)
                    col.woundedBees.Clear(); // all prior wounded defenders fought in this battle, rebuild accurately from survivors
                foreach (var u in b.units)
                {
                    if (!u.isPlayer || u.isStructure || u.isDying || u.hp <= 0f || u.hp >= u.maxHp) continue;
                    var dstCol = u.isLentReinforcement ? (GetColony(u.sourceColony) ?? col) : col;
                    if (dstCol.woundedBees == null) dstCol.woundedBees = new List<WoundedBeeData>();
                    dstCol.woundedBees.Add(new WoundedBeeData { role = u.beeRole, hp = u.hp, maxHp = u.maxHp });
                }
            }
            // Auto-return summary for lent Sub-Colony defense forces (their counts stayed on their origin Sub-Colony; clearing lentByColony frees all living survivors back home!)
            if (b.lentByColony != null && b.lentByColony.Count > 0)
            {
                var returnedByCol = new Dictionary<NodeId, int>();
                foreach (var u in b.units)
                {
                    if (!u.isPlayer || u.isStructure || u.isDying || u.hp <= 0 || !u.isLentReinforcement) continue;
                    returnedByCol[u.sourceColony] = (returnedByCol.TryGetValue(u.sourceColony, out int c) ? c : 0) + 1;
                }
                foreach (var lentColId in b.lentByColony.Keys)
                {
                    var srcCol = GetColony(lentColId);
                    if (srcCol == null) continue;
                    int ret = returnedByCol.TryGetValue(lentColId, out int rc) ? rc : 0;
                    if (ret > 0)
                        Notify($"QUÂN CHI VIỆN TRỞ VỀ: {ret} chiến binh đã tự động bay về {srcCol.nameVi} sau khi hỗ trợ thủ tổ!");
                }
                b.lentByColony.Clear();
            }
            // Release battle reservations cleanly once battle is finished
            b.initialHomeWorkers = b.initialHomeGuards = b.initialHomeSpitters = b.initialHomeTanks = b.initialHomeAssassins = b.initialHomeMages = 0;
            b.reinforcedGuards = b.reinforcedSpitters = b.reinforcedTanks = b.reinforcedAssassins = b.reinforcedMages = 0;
            if (b.kind == BattleKind.InsideHiveDefense && State.mode == GameMode.Campaign)
            {
                // Keep a short, crisp recovery window (~20-27s before next launch, +20s march = ~40-47s between clashes)
                float postBreath = GetChapterRaidSpacing(State.chapter, false) * 0.55f;
                State.globalRaidCooldown = Mathf.Max(State.globalRaidCooldown, postBreath);
            }
            RefreshFogOfWar();
            OnBattleResolved?.Invoke(b);
            OnStateChanged?.Invoke();
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            State.playTimeSeconds += dt;

            TickFlowerClock(dt);
            TickColonies(dt);
            TickSquads(dt);
            TickThreats(dt);
            TickProactiveRaidsAndMiniBosses(dt);
            Combat.Tick(dt, GetColony);

            combatTickAccum += dt;
            while (combatTickAccum >= 1f)
            {
                combatTickAccum -= 1f;
                ResolveCombatSecond();
            }

            if (State.windActiveLeft > 0f) State.windActiveLeft = Mathf.Max(0f, State.windActiveLeft - dt);
            if (State.chapter >= 5)
            {
                State.windClock += dt;
                if (State.windClock >= 20f)
                {
                    State.windClock -= 20f;
                    State.windActiveLeft = 5f;
                    OnAudioEvent?.Invoke("WindPulse");
                }
            }

            if (AutoSaveEnabled)
            {
                saveTimer += dt;
                if (saveTimer >= 15f)
                {
                    saveTimer = 0f;
                    AtomicSaveManager.WriteSave(State);
                }
            }
        }

        void TickProactiveRaidsAndMiniBosses(float dt)
        {
            bool isSandbox = BeeKingDefs.IsSandboxMode(State.mode);
            if (State.mode == GameMode.MacroShowcase || BeeKingDefs.IsEndlessMode(State.mode)) return;

            // 1. ENEMY STRONGHOLD GROWTH OVER TIME (Paused while story/tutorial guidance is active!)
            float growthInterval = Mathf.Max(44f, 72f - State.chapter * 4.5f);
            if (!PauseEnemyAttackTimers)
            foreach (var n in State.nodes)
            {
                if (!n.strongholdActive) continue;
                var def = BeeKingDefs.Nodes[n.id];
                if (!isSandbox && def.chapterRegion > State.chapter + 1 && n.strongholdTierIndex == 0) continue;
                n.strongholdGrowthTimer += dt;
                if (n.strongholdGrowthTimer >= growthInterval)
                {
                    n.strongholdGrowthTimer -= growthInterval;
                    if (n.strongholdGrownGarrison < 8)
                    {
                        n.strongholdGrownGarrison++;
                        n.strongholdHp = Mathf.Min(n.strongholdMaxHp + 60, n.strongholdHp + 8);
                        if (n.discovered && n.strongholdGrownGarrison % 2 == 1)
                            Notify($"Ổ ĐỊCH PHÁT TRIỂN: {def.strongholdNameVi} vừa sinh thêm quân thủ (+{n.strongholdGrownGarrison} lính) — càng để lâu càng đông!");
                    }
                }
            }

            // 2. ROAMING MINI-BOSSES IN BOTH CAMPAIGN & SANDBOX!
            State.miniBossSpawnTimer -= dt;
            if (State.miniBossSpawnTimer <= 0f)
            {
                if (isSandbox)
                {
                    State.miniBossSpawnTimer = 48f;
                    if (State.nodes.Count(n => n.miniBossPresent) < 5)
                    {
                        NodeId[] spotPool = { NodeId.Wildflower, NodeId.PumpkinTrellis, NodeId.LonganGrove, NodeId.PomeloOrchard, NodeId.SunlitOrchard, NodeId.MantisSanctum, NodeId.StagCanyon, NodeId.DragonflyMarsh };
                        var spot = GetNode(spotPool[UnityEngine.Random.Range(0, spotPool.Length)]);
                        if (spot != null && !spot.miniBossPresent)
                        {
                            ThreatType[] mbPool = { ThreatType.OrchidMantisMiniBoss, ThreatType.StagBeetleMiniBoss, ThreatType.DragonflyMiniBoss, ThreatType.HornetBoss };
                            spot.miniBossPresent = true;
                            spot.isRoamingMiniBoss = !spot.strongholdActive;
                            spot.miniBossType = mbPool[UnityEngine.Random.Range(0, mbPool.Length)];
                            OnAudioEvent?.Invoke("HornetWarning");
                            if (spot.discovered)
                                Notify($"BOSS MẠNH XUẤT HIỆN tại {BeeKingDefs.Nodes[spot.id].nameVi}! Hãy tập kết quân tiêu diệt!");
                        }
                    }
                }
                else if (State.playTimeSeconds >= 45f)
                {
                    // Campaign Roaming Mini-Bosses: patrol non-stronghold flower/hollow nodes so players regularly encounter Mini-Bosses!
                    State.miniBossSpawnTimer = 80f;
                    int activeRoaming = State.nodes.Count(n => n.miniBossPresent && n.isRoamingMiniBoss);
                    if (activeRoaming < 1)
                    {
                        NodeId[] roamPool = { NodeId.Wildflower, NodeId.PumpkinTrellis, NodeId.PomeloOrchard, NodeId.DitchHollow };
                        var candidates = roamPool.Select(GetNode)
                            .Where(x => x != null && !x.strongholdActive && !x.miniBossPresent && !x.isOwned)
                            .OrderByDescending(x => x.discovered)
                            .ToList();
                        if (candidates.Count > 0)
                        {
                            var spot = candidates[UnityEngine.Random.Range(0, Mathf.Min(2, candidates.Count))];
                            ThreatType[] mbPool = { ThreatType.OrchidMantisMiniBoss, ThreatType.StagBeetleMiniBoss, ThreatType.DragonflyMiniBoss };
                            spot.miniBossPresent = true;
                            spot.isRoamingMiniBoss = true;
                            spot.discovered = true;
                            spot.miniBossType = mbPool[UnityEngine.Random.Range(0, mbPool.Length)];
                            string mbName = BeeKingDefs.Enemies[spot.miniBossType].nameVi;
                            OnAudioEvent?.Invoke("HornetWarning");
                            Notify($"BOSS PHỤ TUẦN TRA: {mbName} vừa xuất hiện tại {BeeKingDefs.Nodes[spot.id].nameVi}! Hạ để nhận +1 Dấu & kho báu lớn!");
                        }
                    }
                }
            }

            if (PauseEnemyAttackTimers) return;
            // In Campaign, initial stronghold nextRaidTimer directly controls the exact 1st raid launch (30s C1 / 38s C2-C3 / 45s C4-C6) without extra hidden grace stacking!
            if (isSandbox && State.playTimeSeconds < 16f) return;

            // Pause raid launches while the Hive is ALREADY under attack
            if (ActiveBattles.Any(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense)) return;
            if (State.globalRaidCooldown > 0f)
                State.globalRaidCooldown = Mathf.Max(0f, State.globalRaidCooldown - dt);

            float raidSpacing = GetChapterRaidSpacing(State.chapter, isSandbox);
            int maxConcurrentRaids = isSandbox ? 2 : 1;
            foreach (var n in State.nodes)
            {
                if (!n.strongholdActive) continue;
                var def = BeeKingDefs.Nodes[n.id];
                if (!isSandbox && def.chapterRegion > State.chapter + 1 && n.strongholdTierIndex == 0) continue;
                if (n.nextRaidTimer > 0f) n.nextRaidTimer = Mathf.Max(0f, n.nextRaidTimer - dt);
                if (n.nextRaidTimer <= 0f && State.globalRaidCooldown <= 0f)
                {
                    n.nextRaidTimer = raidSpacing + def.chapterRegion * 6f;
                    int activeRaids = State.threats.Count(t => t.isActive && t.isProactiveRaid);
                    if (activeRaids < maxConcurrentRaids && !State.threats.Any(t => t.isActive && t.isProactiveRaid && t.originStronghold == n.id))
                    {
                        var ownedSubCols = State.colonies.Where(c => c.isOwned && !c.isMotherHive && c.hiveHp > 0).ToList();
                        NodeId raidTarget = (ownedSubCols.Count > 0 && UnityEngine.Random.value < 0.28f)
                            ? ownedSubCols[UnityEngine.Random.Range(0, ownedSubCols.Count)].colonyId
                            : NodeId.MotherHive;
                        string targetName = GetColony(raidTarget)?.nameVi ?? "Tổ Mẹ";
                        var raid = new ThreatData
                        {
                            threatId = NewId("raid"),
                            type = def.garrisonEnemyType,
                            node = n.id,
                            targetColony = raidTarget,
                            hp = 40 + def.chapterRegion * 11,
                            maxHp = 40 + def.chapterRegion * 11,
                            attack = 3 + def.chapterRegion / 2,
                            isActive = true,
                            isProactiveRaid = true,
                            originStronghold = n.id,
                            pathProgress = 0f,
                            marchTotalSeconds = 20f
                        };
                        State.threats.Add(raid);
                        State.globalRaidCooldown = raidSpacing;
                        // Ensure other strongholds stay cleanly staggered behind the global raid gate
                        float minStagger = raidSpacing * 0.55f;
                        foreach (var other in State.nodes)
                            if (other.id != n.id && other.strongholdActive && other.nextRaidTimer > 0f && other.nextRaidTimer < minStagger)
                                other.nextRaidTimer = minStagger;
                        OnAudioEvent?.Invoke("AntTrail");
                        Notify($"TẬP KÍCH TỔ ONG! Quân từ {def.strongholdNameVi} đang kéo về {targetName} để trộm ấu trùng & phá Lõi Tổ!");
                        break;
                    }
                }
            }
        }

        public static float GetChapterRaidSpacing(int chapter, bool isSandbox = false)
        {
            if (isSandbox) return 38f;
            return chapter switch
            {
                1 => 44f,
                2 => 50f,
                3 => 46f,
                4 => 42f,
                5 => 38f,
                _ => 36f
            };
        }

        void TickFlowerClock(float dt)
        {
            foreach (var n in State.nodes)
            {
                var def = BeeKingDefs.Nodes[n.id];
                if (n.silkClearedTimer > 0f)
                {
                    n.silkClearedTimer = Mathf.Max(0f, n.silkClearedTimer - dt);
                    if (n.silkClearedTimer == 0f) n.silkActive = true;
                }
                if (n.heldByRival && n.rivalHoldLeft > 0f)
                {
                    n.rivalHoldLeft = Mathf.Max(0f, n.rivalHoldLeft - dt);
                    if (n.rivalHoldLeft == 0f) n.heldByRival = false;
                }
                if (def.type != NodeType.FlowerPatch) continue;

                n.cycleClock = (n.cycleClock + dt) % BeeKingDefs.FlowerCycleSeconds;
                float t = (n.cycleClock - def.cycleOffset + BeeKingDefs.FlowerCycleSeconds) % BeeKingDefs.FlowerCycleSeconds;
                bool shouldBloom = t < def.bloomDuration;
                if (shouldBloom && !n.isBlooming)
                {
                    n.isBlooming = true;
                    n.currentNectar = def.maxNectar;
                    n.currentPollen = def.maxPollen;
                    if (n.discovered) OnAudioEvent?.Invoke("BloomOpen");
                }
                else if (!shouldBloom && n.isBlooming)
                {
                    n.isBlooming = false;
                    if (n.discovered) OnAudioEvent?.Invoke("BloomWilt");
                }

                if (n.id == NodeId.Wildflower)
                {
                    n.wildflowerRegenTimer += dt;
                    if (n.wildflowerRegenTimer >= BeeKingDefs.WildflowerGuaranteeInterval)
                    {
                        n.wildflowerRegenTimer -= BeeKingDefs.WildflowerGuaranteeInterval;
                        n.currentNectar = Mathf.Min(def.maxNectar, Mathf.Max(6, n.currentNectar + 6));
                        n.currentPollen = Mathf.Min(def.maxPollen, Mathf.Max(3, n.currentPollen + 3));
                        n.isBlooming = true;
                    }
                }
            }
        }

        void TickColonies(float dt)
        {
            if (depletedWarnCooldown > 0f) depletedWarnCooldown = Mathf.Max(0f, depletedWarnCooldown - dt);
            foreach (var col in State.colonies.ToList())
            {
                if (!col.isOwned) continue;
                if (col.blockadeLeft > 0f)
                {
                    col.blockadeLeft = Mathf.Max(0f, col.blockadeLeft - dt);
                    if (col.blockadeLeft == 0f) Notify($"{col.nameVi} đã hết phong tỏa!");
                }
                if (col.antAttackCooldown > 0f) col.antAttackCooldown = Mathf.Max(0f, col.antAttackCooldown - dt);
                if (col.royalJellyLeft > 0f) col.royalJellyLeft = Mathf.Max(0f, col.royalJellyLeft - dt);

                float tierBonus = col.MaxUnlockedTier >= 2 ? 1.40f : 1f;
                float jellyMul = col.royalJellyLeft > 0f ? 2.0f : 1.0f;
                float bloomMul = HasBlessing(BlessingId.GoldenLarvaBloom) ? 1.14f : 1.0f;
                col.queenLayTimer -= dt * tierBonus * jellyMul * bloomMul;
                if (col.queenLayTimer <= 0f)
                {
                    col.queenLayTimer = BeeKingDefs.QueenLarvaInterval;
                    if (col.pendingLarvae < 10)
                    {
                        col.pendingLarvae++;
                        if (col.autoRecruitLarvae) HatchLarvaAs(col.colonyId, col.autoRecruitRole, false);
                    }
                }

                TickRecoveryList(col.recoveringWorkers, dt);
                TickRecoveryList(col.recoveringScouts, dt);
                TickRecoveryList(col.recoveringGuards, dt);
                TickRecoveryList(col.recoveringSpitters, dt);
                TickRecoveryList(col.recoveringTanks, dt);
                TickRecoveryList(col.recoveringAssassins, dt);
                TickRecoveryList(col.recoveringMages, dt);
                TickRecoveryList(col.recoveringYoungQueens, dt);

                if (col.woundedBees != null && col.woundedBees.Count > 0)
                {
                    int beds = col.HealingBedCount;
                    for (int wi = col.woundedBees.Count - 1; wi >= 0; wi--)
                    {
                        float rate = wi < beds ? 1.6f : 0.22f;
                        col.woundedBees[wi].hp += rate * dt;
                        if (col.woundedBees[wi].hp >= col.woundedBees[wi].maxHp)
                        {
                            col.woundedBees.RemoveAt(wi);
                            OnAudioEvent?.Invoke("Recovered");
                        }
                    }
                }

                if (col.autoWaxEnabled && col.nectar >= 4 && col.wax + 2 <= col.WaxCap)
                {
                    for (int t = 1; t <= col.MaxUnlockedTier; t++)
                    {
                        var arr = col.GetCellsForTier(t);
                        int max = col.GetCellCountForTier(t);
                        bool pressed = false;
                        for (int i = 0; i < max; i++)
                        {
                            var wc = arr[i];
                            if (wc != null && wc.room == RoomType.WaxWorkshop && wc.IsReady && wc.queue.Count == 0)
                            {
                                EnqueueOrder(col.colonyId, i, OrderType.WaxPress, t);
                                pressed = true;
                                break;
                            }
                        }
                        if (pressed) break;
                    }
                }

                // Auto-Foraging Nectar & Pollen loop using REAL colony workers only!
                if (col.autoForageEnabled && col.CountReadyRooms(RoomType.HoneyPollenStorage) > 0)
                {
                    // Keep slider assignments within real worker count
                    if (col.autoNectarWorkers + col.autoPollenWorkers > col.workers)
                    {
                        col.autoNectarWorkers = Mathf.Min(col.autoNectarWorkers, col.workers);
                        col.autoPollenWorkers = Mathf.Min(col.autoPollenWorkers, Mathf.Max(0, col.workers - col.autoNectarWorkers));
                    }
                    col.autoForageTimer -= dt;
                    if (col.autoForageTimer <= 0f)
                    {
                        col.autoForageTimer = 1.6f;
                        col.forageDepletedWaitingExplore = false;
                        col.forageDepletedMsg = "";
                        TryDispatchAutoForager(col, ResourceType.Nectar, col.autoNectarWorkers);
                        TryDispatchAutoForager(col, ResourceType.Pollen, col.autoPollenWorkers);
                    }
                }

                // Autonomous Self-Developing Sub-Colony AI (tự khai thác, tự xây buồng, tự tuyển quân & tự chia sẻ tài nguyên về Tổ Mẹ!)
                if (!col.isMotherHive && col.autoDevelopEnabled && col.hiveHp > 0)
                {
                    TickAutonomousSubColony(col, dt);
                }

                for (int tier = 1; tier <= col.MaxUnlockedTier; tier++)
                {
                    var arr = col.GetCellsForTier(tier);
                    int max = col.GetCellCountForTier(tier);
                    if (arr == null) continue;
                    for (int i = 0; i < max; i++)
                    {
                        var cell = arr[i];
                        if (cell == null || cell.room == RoomType.Empty) continue;

                        if (cell.hasWaxBorer)
                        {
                            if (cell.borerCrackLeft > 0f)
                            {
                                cell.borerCrackLeft = Mathf.Max(0f, cell.borerCrackLeft - dt);
                                if (cell.borerCrackLeft == 0f) { cell.borerStallLeft = 20f; OnAudioEvent?.Invoke("BorerChew"); }
                            }
                            else if (cell.borerStallLeft > 0f)
                            {
                                cell.borerStallLeft = Mathf.Max(0f, cell.borerStallLeft - dt);
                                if (cell.borerStallLeft == 0f) cell.hasWaxBorer = false;
                                continue;
                            }
                        }

                        if (cell.buildLeft > 0f)
                        {
                            if (col.queuedBuildCell == i && col.queuedBuildTier == tier) continue;
                            cell.buildLeft = Mathf.Max(0f, cell.buildLeft - dt);
                            if (cell.buildLeft == 0f)
                            {
                                State.totalRoomsBuilt++;
                                OnAudioEvent?.Invoke("BuildDone");
                                Notify($"{BeeKingDefs.Rooms[cell.room].nameVi} đã hoàn thành!");
                                PromoteQueuedBuildIfIdle(col);
                            }
                            continue;
                        }

                        float speedMul = (cell.mamAssigned ? 1.333333f : 1f) * tierBonus * jellyMul;
                        float step = dt * speedMul;
                        while (cell.queue.Count > 0 && step > 0f)
                        {
                            var b = cell.queue[0];
                            if (b.timeLeft > step) { b.timeLeft -= step; break; }
                            step -= b.timeLeft;
                            CompleteBatch(col, i, b);
                            cell.queue.RemoveAt(0);
                        }
                    }
                }

                if (col.hasPinnedRoute && col.CountReadyRooms(RoomType.DanceFloor) > 0 && ActiveSquadsFrom(col.colonyId) < BeeKingDefs.MaxActiveSquadsPerColony)
                {
                    bool hazardNearby = State.threats.Any(t => t.isActive && (t.node == col.pinnedTarget || t.targetColony == col.colonyId));
                    var pNode = GetNode(col.pinnedTarget);
                    bool patchHasStock = pNode != null && pNode.isBlooming && (col.pinnedResource == ResourceType.Nectar ? pNode.currentNectar > 0 : pNode.currentPollen > 0);
                    bool depotHasSpace = col.pinnedResource == ResourceType.Nectar ? col.nectar < col.NectarCap : col.pollen < col.PollenCap;
                    if (!col.stopAfterCurrentTrip && !hazardNearby && patchHasStock && depotHasSpace && FreeWorkers(col) >= col.pinnedWorkers && FreeGuards(col) >= col.pinnedGuards)
                        DispatchSquad(col.colonyId, col.pinnedTarget, SquadTask.Forage, col.pinnedResource, col.pinnedWorkers, 0, col.pinnedGuards, false, SpecialistId.None, MutationId.None, false, true, "Tuyến Lặp Tự Động");
                }

                // Passive Hive Core repair by workers when hive is safe
                if (col.hiveHp < col.HiveMaxHp && col.workers > 0 && !ActiveBattles.Any(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == col.colonyId))
                {
                    hiveRepairAccum += dt * 0.5f;
                    if (hiveRepairAccum >= 1f)
                    {
                        int add = Mathf.FloorToInt(hiveRepairAccum);
                        hiveRepairAccum -= add;
                        col.hiveHp = Mathf.Min(col.HiveMaxHp, col.hiveHp + add);
                    }
                }
            }
            RefreshFogOfWar();
        }

        void TickRecoveryList(List<float> list, float dt)
        {
            if (list == null) return;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                list[i] -= dt;
                if (list[i] <= 0f) { list.RemoveAt(i); OnAudioEvent?.Invoke("Recovered"); }
            }
        }

        void CompleteBatch(ColonyData col, int cellIdx, BroodBatchData b)
        {
            switch (b.order)
            {
                case OrderType.Worker: col.workers += 2; State.telemetry.larvaeRecruited += 2; OnUnitHatched?.Invoke(col.colonyId, cellIdx, b.order); OnAudioEvent?.Invoke("Hatch"); break;
                case OrderType.Scout: col.scouts += 1; State.telemetry.larvaeRecruited += 1; RefreshFogOfWar(); OnUnitHatched?.Invoke(col.colonyId, cellIdx, b.order); OnAudioEvent?.Invoke("Hatch"); break;
                case OrderType.Guard: col.guards += 2; State.telemetry.larvaeRecruited += 2; OnUnitHatched?.Invoke(col.colonyId, cellIdx, b.order); OnAudioEvent?.Invoke("TrainGuard"); break;
                case OrderType.VenomSpitter: col.venomSpitters += 2; State.telemetry.larvaeRecruited += 2; OnUnitHatched?.Invoke(col.colonyId, cellIdx, b.order); OnAudioEvent?.Invoke("TrainGuard"); break;
                case OrderType.ArmorTank: col.armorTanks += 1; State.telemetry.larvaeRecruited += 1; OnUnitHatched?.Invoke(col.colonyId, cellIdx, b.order); OnAudioEvent?.Invoke("TrainGuard"); break;
                case OrderType.WindAssassin: col.windAssassins += 2; State.telemetry.larvaeRecruited += 2; OnUnitHatched?.Invoke(col.colonyId, cellIdx, b.order); OnAudioEvent?.Invoke("TrainGuard"); break;
                case OrderType.PollenMage: col.pollenMages += 1; State.telemetry.larvaeRecruited += 1; OnUnitHatched?.Invoke(col.colonyId, cellIdx, b.order); OnAudioEvent?.Invoke("TrainGuard"); break;
                case OrderType.Larva:
                    col.pendingLarvae += 2;
                    if (col.autoRecruitLarvae) HatchLarvaAs(col.colonyId, col.autoRecruitRole, false);
                    OnUnitHatched?.Invoke(col.colonyId, cellIdx, b.order);
                    OnAudioEvent?.Invoke("Hatch");
                    Notify("Ấu trùng vừa nở! Hãy chọn loài ong cần tuyển.");
                    break;
                case OrderType.YoungQueen: col.youngQueens += 1; OnUnitHatched?.Invoke(col.colonyId, cellIdx, b.order); OnAudioEvent?.Invoke("QueenHatch"); break;
                case OrderType.WaxPress: col.wax = Mathf.Min(col.WaxCap, col.wax + 2); OnAudioEvent?.Invoke("WaxDeposit"); break;
                case OrderType.QueenUpgrade:
                    col.queenLevel = Mathf.Min(3, col.queenLevel + 1);
                    col.hiveHp = Mathf.Min(col.HiveMaxHp, col.hiveHp + 24);
                    OnAudioEvent?.Invoke("QueenUpgrade");
                    Notify($"Buồng Chúa đạt cấp {col.queenLevel}! Lõi Tổ tăng sức bền lên {col.HiveMaxHp} HP.");
                    break;
            }
        }

        void TickSquads(float dt)
        {
            var finished = new List<SquadData>();
            var forageCompleting = new List<SquadData>();

            foreach (var sq in State.squads.ToList())
            {
                if (sq.shieldLeft > 0f) { sq.shieldLeft = Mathf.Max(0f, sq.shieldLeft - dt); if (sq.shieldLeft == 0f) OnAudioEvent?.Invoke("ShieldOff"); }
                if (sq.shieldCooldown > 0f) sq.shieldCooldown = Mathf.Max(0f, sq.shieldCooldown - dt);
                if (sq.pollenShieldLeft > 0f) sq.pollenShieldLeft = Mathf.Max(0f, sq.pollenShieldLeft - dt);

                if (sq.state == SquadState.ScoutingWatch)
                {
                    // Stationed Scout hovers on watch providing continuous live vision over this sector!
                    continue;
                }
                if (sq.state == SquadState.WaitingOverflow)
                {
                    var home = GetColony(sq.homeColony);
                    if (home != null && TryDepositCargo(home.colonyId, sq.deliveryTransactionId, sq.cargoType, sq.cargoAmount, out _, out int rem))
                    {
                        sq.cargoAmount = rem;
                        if (rem == 0) finished.Add(sq);
                    }
                    continue;
                }
                if (sq.state == SquadState.Snared)
                {
                    sq.snareLeft = Mathf.Max(0f, sq.snareLeft - dt);
                    if (sq.TotalCombatCount > 0 && sq.snareLeft > 2f) sq.snareLeft = 2f;
                    if (sq.snareLeft == 0f) { if (sq.TotalCombatCount > 0) OnAudioEvent?.Invoke("SilkBreak"); sq.state = sq.cargoAmount > 0 ? SquadState.ReturningHome : SquadState.MovingToTarget; }
                    continue;
                }
                if (sq.state == SquadState.Retreating)
                {
                    sq.disengageLeft = Mathf.Max(0f, sq.disengageLeft - dt);
                    if (sq.disengageLeft == 0f) StartReturnHome(sq);
                    continue;
                }
                if (sq.state == SquadState.InCombat)
                {
                    bool hasSwarmBattle = ActiveBattles.Any(b => !b.isFinished && (b.squadId == sq.squadId || (b.kind != BattleKind.InsideHiveDefense && b.homeColony == sq.homeColony && b.mapNode == sq.currentNode)));
                    bool hasEnemy = State.threats.Any(t => t.isActive && t.node == sq.currentNode);
                    if (!hasSwarmBattle && !hasEnemy)
                    {
                        if (sq.task == SquadTask.GuardHold)
                        {
                            sq.stationarySeconds += dt;
                            if (!sq.holdBuffActive && sq.stationarySeconds >= BeeKingDefs.HoldPointWarmupSeconds) { sq.holdBuffActive = true; OnAudioEvent?.Invoke("HoldPoint"); }
                        }
                        else if (sq.task == SquadTask.Reinforce || sq.task == SquadTask.Escort || sq.cargoAmount > 0)
                        {
                            StartReturnHome(sq);
                        }
                        else if (sq.currentNode == sq.targetNode) BeginTaskAtTarget(sq);
                        else sq.state = SquadState.MovingToTarget;
                    }
                    continue;
                }

                if (sq.state == SquadState.MovingToTarget || sq.state == SquadState.ReturningHome)
                {
                    bool returning = sq.state == SquadState.ReturningHome;
                    float spd = ComputeSquadSpeed(sq, returning);
                    sq.segmentProgress += (spd * dt) / Mathf.Max(0.5f, sq.segmentDistance);

                    if (!returning && !HasBlessing(BlessingId.SwiftForager) && sq.routePath != null && sq.routeIndex + 1 < sq.routePath.Count &&
                        sq.routePath[sq.routeIndex + 1] == NodeId.CrossroadsHollow && !sq.useDetour)
                    {
                        var cross = GetNode(NodeId.CrossroadsHollow);
                        if (cross != null && cross.silkActive && sq.segmentProgress >= 0.45f)
                        {
                            var spider = State.threats.Find(t => t.isActive && t.type == ThreatType.SpiderAmbusher && t.node == NodeId.CrossroadsHollow);
                            if (spider != null && spider.spiderSnareCooldown <= 0f)
                            {
                                spider.spiderSnareCooldown = 12f;
                                sq.snareLeft = sq.TotalCombatCount > 0 ? 2f : 4f;
                                sq.state = SquadState.Snared;
                                OnAudioEvent?.Invoke("SilkSnare");
                                Notify("Đội dính bẫy tơ nhện!");
                                continue;
                            }
                        }
                    }

                    if (sq.segmentProgress >= 1f)
                    {
                        sq.segmentProgress = 0f;
                        if (sq.routePath != null && sq.routeIndex + 1 < sq.routePath.Count)
                        {
                            sq.routeIndex++;
                            sq.currentNode = sq.routePath[sq.routeIndex];
                            if (sq.routeIndex + 1 < sq.routePath.Count)
                                sq.segmentDistance = EdgeDistance(sq.routePath[sq.routeIndex], sq.routePath[sq.routeIndex + 1], sq.useDetour, sq.useWestBypass);
                        }
                        if (sq.routePath == null || sq.routeIndex >= sq.routePath.Count - 1)
                        {
                            sq.currentNode = returning ? sq.homeColony : sq.targetNode;
                            if (returning) { if (ArriveAtHomeColony(sq)) finished.Add(sq); }
                            else if (BeginTaskAtTarget(sq)) finished.Add(sq);
                        }
                    }
                    continue;
                }

                if (sq.state == SquadState.DoingTask || sq.state == SquadState.Settling)
                {
                    sq.taskTimer += dt;
                    if (sq.taskTimer >= sq.taskDuration)
                    {
                        if (sq.task == SquadTask.Forage) forageCompleting.Add(sq);
                        else CompleteNonForageTask(sq);
                    }
                }
            }

            if (forageCompleting.Count > 0) ResolveForageCompletion(forageCompleting);
            if (finished.Count > 0)
            {
                foreach (var sq in finished) State.squads.Remove(sq);
                OnStateChanged?.Invoke();
            }
        }

        bool BeginTaskAtTarget(SquadData sq)
        {
            var node = GetNode(sq.targetNode);

            // Lent defense aid from a sister colony arrives at the besieged hive -> join InsideHiveDefense immediately (or fly home if defense already ended)
            if (sq.isLentDefenseAid)
            {
                var fromCol = GetColony(sq.homeColony) ?? MotherColony;
                var targetHiveBat = ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == sq.targetNode);
                if (targetHiveBat != null && sq.TotalCombatCount > 0)
                {
                    var specs = ExtractSquadCombatSpecs(sq, fromCol);
                    int injected = Combat.AddLiveReinforcementsWithExactHp(targetHiveBat, fromCol, specs, fromCol.colonyId, $"CHI VIỆN TỪ {fromCol.nameVi.ToUpper()} +{specs.Count}!");
                    OnAudioEvent?.Invoke("Reinforce");
                    var dstCol = GetColony(sq.targetNode);
                    Notify($"CHI VIỆN ĐÃ TỚI: +{injected} chiến binh từ {fromCol.nameVi} đã xông vào bảo vệ {(dstCol != null ? dstCol.nameVi : "tổ")}!");
                    return true;
                }
                StartReturnHome(sq);
                return false;
            }

            if (sq.TotalCombatCount > 0)
            {
                // If an active away battle is ALREADY underway at this node, physically merge these flying reinforcements into it!
                var activeAway = ActiveBattles.Find(b => !b.isFinished && b.kind != BattleKind.InsideHiveDefense && b.mapNode == sq.targetNode && b.homeColony == sq.homeColony);
                if (activeAway != null)
                {
                    sq.currentNode = sq.targetNode;
                    sq.segmentProgress = 0f;
                    sq.state = SquadState.InCombat;
                    Combat.JoinExistingBattle(activeAway, sq, GetColony(sq.homeColony) ?? MotherColony);
                    OnAudioEvent?.Invoke("Reinforce");
                    Notify($"TIẾP VIỆN ĐÃ TỚI: +{sq.TotalCombatCount} chiến binh đã vào chiến trường {BeeKingDefs.Nodes[sq.targetNode].nameVi}!");
                    return false;
                }
                if (node != null && node.strongholdActive && (sq.task == SquadTask.Reinforce || sq.task == SquadTask.Escort || sq.task == SquadTask.GuardHold))
                {
                    LaunchStrongholdAssault(sq.targetNode, sq);
                    return false;
                }
                if (node != null && node.miniBossPresent)
                {
                    var mbInfo = BeeKingDefs.Enemies.TryGetValue(node.miniBossType, out var ce) ? ce : BeeKingDefs.Enemies[ThreatType.OrchidMantisMiniBoss];
                    LaunchSkirmishAtNode(sq.targetNode, sq, new ThreatData { threatId = NewId("mb"), type = node.miniBossType, node = sq.targetNode, hp = mbInfo.baseHp, maxHp = mbInfo.baseHp, attack = mbInfo.baseAttack, isActive = true });
                    return false;
                }
            }

            if (sq.task == SquadTask.Scout)
            {
                sq.state = SquadState.DoingTask; sq.taskTimer = 0f;
                sq.taskDuration = sq.mutation == MutationId.MistAntennae ? BeeKingDefs.FastScoutSeconds : BeeKingDefs.BaseScoutSeconds;
                return false;
            }
            if (sq.task == SquadTask.Forage)
            {
                sq.state = SquadState.DoingTask; sq.taskTimer = 0f;
                sq.taskDuration = (sq.mutation == MutationId.ExpandedHoneyCrop && sq.cargoType == ResourceType.Nectar) ? BeeKingDefs.ExtendedHarvestSeconds : BeeKingDefs.BaseHarvestSeconds;
                OnAudioEvent?.Invoke("Land");
                return false;
            }
            if (sq.task == SquadTask.Settle)
            {
                if (node.heldByRival || node.contested || node.strongholdActive)
                {
                    sq.state = SquadState.InCombat;
                    if (node.strongholdActive) LaunchStrongholdAssault(sq.targetNode, sq);
                    return false;
                }
                sq.state = SquadState.Settling; sq.taskTimer = 0f; sq.taskDuration = BeeKingDefs.SettleBuildSeconds;
                Notify("Đoàn đang dựng tổ con (20s)...");
                return false;
            }
            if (sq.task == SquadTask.GuardHold || sq.task == SquadTask.Reinforce || sq.task == SquadTask.Escort)
            {
                var th = State.threats.FirstOrDefault(t => t.isActive && t.node == sq.targetNode && t.telegraphLeft <= 0f);
                if (th != null && sq.TotalCombatCount > 0 && !Combat.ActiveBattles.Any(b => !b.isFinished && b.mapNode == sq.targetNode))
                {
                    LaunchSkirmishAtNode(sq.targetNode, sq, th);
                    return false;
                }
                if (sq.task == SquadTask.GuardHold)
                {
                    sq.state = SquadState.InCombat;
                    sq.stationarySeconds = 0f;
                    return false;
                }
                // No enemy left at target -> return home immediately instead of getting stuck!
                StartReturnHome(sq);
            }
            return false;
        }

        void ResolveForageCompletion(List<SquadData> completing)
        {
            foreach (var grp in completing.GroupBy(s => new { s.targetNode, s.cargoType }))
            {
                var node = GetNode(grp.Key.targetNode);
                int avail = grp.Key.cargoType == ResourceType.Nectar ? node.currentNectar : node.currentPollen;
                var ordered = grp.OrderByDescending(s => s.taskTimer - s.taskDuration).ToList();
                int totalDesired = ordered.Sum(ComputeSquadMaxCargo);

                if (avail >= totalDesired)
                {
                    foreach (var sq in ordered)
                    {
                        int take = ComputeSquadMaxCargo(sq);
                        if (grp.Key.cargoType == ResourceType.Nectar) node.currentNectar -= take;
                        else node.currentPollen -= take;
                        sq.cargoAmount = take;
                        sq.deliveryTransactionId = NewId("tx");
                        OnAudioEvent?.Invoke(grp.Key.cargoType == ResourceType.Nectar ? "NectarSip" : "PollenBrush");
                        OnAudioEvent?.Invoke("LoadFull");
                        StartReturnHome(sq);
                    }
                }
                else
                {
                    int totalWorkers = Mathf.Max(1, ordered.Sum(s => s.workers));
                    int remainingPool = avail;
                    for (int i = 0; i < ordered.Count; i++)
                    {
                        var sq = ordered[i];
                        int maxTake = ComputeSquadMaxCargo(sq);
                        int share = i == ordered.Count - 1 ? remainingPool : Mathf.FloorToInt(avail * (sq.workers / (float)totalWorkers));
                        int take = Mathf.Clamp(share, 0, Mathf.Min(maxTake, remainingPool));
                        remainingPool -= take;
                        if (grp.Key.cargoType == ResourceType.Nectar) node.currentNectar -= take;
                        else node.currentPollen -= take;
                        sq.cargoAmount = take;
                        sq.deliveryTransactionId = NewId("tx");
                        StartReturnHome(sq);
                    }
                }
            }
        }

        void TryDispatchAutoForager(ColonyData col, ResourceType res, int desiredWorkers)
        {
            if (desiredWorkers <= 0 || ActiveSquadsFrom(col.colonyId) >= BeeKingDefs.MaxActiveSquadsPerColony) return;
            int alreadyAssigned = BusyForageWorkers(col.colonyId, res);
            if (alreadyAssigned >= desiredWorkers) return;
            bool depotHasSpace = res == ResourceType.Nectar ? col.nectar < col.NectarCap : col.pollen < col.PollenCap;
            if (!depotHasSpace) return;
            int sendW = Mathf.Min(desiredWorkers - alreadyAssigned, FreeWorkers(col));
            if (sendW <= 0) return;

            // STRICT FOG-OF-WAR RULE: Auto-foragers ONLY harvest DISCOVERED patches (NEVER enter fogged zones!)
            NodeRuntimeData bestNode = null;
            float bestScore = -1f;
            Vector3 colPos = NodeWorldPos(col.colonyId);
            foreach (var n in State.nodes)
            {
                if (!n.discovered || !n.isBlooming) continue;
                var def = BeeKingDefs.Nodes[n.id];
                if (def.type != NodeType.FlowerPatch) continue;
                int stock = res == ResourceType.Nectar ? n.currentNectar : n.currentPollen;
                if (stock < 2) continue;
                if (State.threats.Any(t => t.isActive && t.node == n.id)) continue;
                float dist = Mathf.Max(4f, Vector3.Distance(colPos, NodeWorldPos(n.id)));
                float score = stock / dist;
                if (score > bestScore) { bestScore = score; bestNode = n; }
            }
            if (bestNode != null)
            {
                DispatchSquad(col.colonyId, bestNode.id, SquadTask.Forage, res, sendW, 0, 0, false, SpecialistId.None, MutationId.None, false, true, res == ResourceType.Nectar ? "Tự Động Kiếm Mật" : "Tự Động Kiếm Phấn");
            }
            else
            {
                // All discovered patches are depleted -> warn player & WAIT for Scout exploration!
                col.forageDepletedWaitingExplore = true;
                string resName = res == ResourceType.Nectar ? "Mật Hoa" : "Phấn Hoa";
                col.forageDepletedMsg = $"Hết {resName} ở vùng đã khám phá! Hãy mua & cử Ong Trinh Sát mở thêm sương mù!";
                if (depletedWarnCooldown <= 0f)
                {
                    depletedWarnCooldown = 18f;
                    Notify($"HẾT {resName.ToUpper()} tại vùng đã mở! Ong Thợ đang chờ — hãy cử Ong Trinh Sát mở thêm khu vực mới!");
                }
            }
        }

        void CompleteNonForageTask(SquadData sq)
        {
            if (sq.task == SquadTask.Scout)
            {
                var node = GetNode(sq.targetNode);
                bool firstDisc = !node.discovered;
                node.discovered = true;
                node.scoutSurveyRevealedAdjacent = true;
                State.telemetry.scoutsCompleted++;

                // ONE-TIME CONSUMABLE SCOUT: illuminates target zone permanently, then vanishes so player recruits Scouts continuously!
                var home = GetColony(sq.homeColony) ?? MotherColony;
                if (home != null)
                {
                    home.scouts = Mathf.Max(0, home.scouts - Mathf.Max(1, sq.scouts));
                    if (firstDisc)
                    {
                        home.nectar = Mathf.Min(home.NectarCap, home.nectar + 2);
                        home.pollen = Mathf.Min(home.PollenCap, home.pollen + 1);
                    }
                    home.forageDepletedWaitingExplore = false;
                }

                var def = BeeKingDefs.Nodes[sq.targetNode];
                State.squads.Remove(sq);
                RefreshFogOfWar();
                OnAudioEvent?.Invoke("ScoutReveal");
                if (firstDisc)
                {
                    string enemyReveal = node.strongholdActive ? $" — PHÁT HIỆN: {def.strongholdNameVi}!" : "";
                    Notify($"Trinh Sát đã soi sáng {def.nameVi}{enemyReveal} (+4 Mật, +2 Phấn) và hoàn thành sứ mệnh!");
                }
                else
                {
                    Notify($"Trinh Sát đã hoàn thành soi sáng {def.nameVi}!");
                }
                return;
            }
            if (sq.task == SquadTask.Settle)
            {
                var node = GetNode(sq.targetNode);
                node.isOwned = true; node.discovered = true;
                var homeCol = GetColony(sq.homeColony) ?? MotherColony;
                if (homeCol != null)
                {
                    homeCol.workers = Mathf.Max(0, homeCol.workers - sq.workers);
                    homeCol.scouts = Mathf.Max(0, homeCol.scouts - sq.scouts);
                    homeCol.guards = Mathf.Max(0, homeCol.guards - sq.guards);
                    homeCol.venomSpitters = Mathf.Max(0, homeCol.venomSpitters - sq.venomSpitters);
                    homeCol.armorTanks = Mathf.Max(0, homeCol.armorTanks - sq.armorTanks);
                    homeCol.windAssassins = Mathf.Max(0, homeCol.windAssassins - sq.windAssassins);
                    homeCol.pollenMages = Mathf.Max(0, homeCol.pollenMages - sq.pollenMages);
                    homeCol.youngQueens = Mathf.Max(0, homeCol.youngQueens - sq.youngQueens);
                }
                var newCol = CreateColony(sq.targetNode, BeeKingDefs.Nodes[sq.targetNode].nameVi, false);
                newCol.workers = Mathf.Max(2, sq.workers);
                newCol.scouts = Mathf.Max(1, sq.scouts);
                newCol.guards = sq.guards;
                newCol.venomSpitters = sq.venomSpitters;
                newCol.armorTanks = sq.armorTanks;
                newCol.windAssassins = sq.windAssassins;
                newCol.pollenMages = sq.pollenMages;
                newCol.youngQueens = 0;
                // Seed the new 1-tier Sub-Colony with the exact starting resources sent by Mother Hive so it auto-develops immediately!
                newCol.nectar = Mathf.Max(BeeKingDefs.SettleNectarCost, sq.settleReserveNectar);
                newCol.pollen = Mathf.Max(BeeKingDefs.SettlePollenCost, sq.settleReservePollen);
                newCol.wax = Mathf.Max(BeeKingDefs.SettleWaxCost, sq.settleReserveWax);
                newCol.pendingLarvae = 2;
                newCol.autoDevelopEnabled = true;
                newCol.autoForageEnabled = true;
                newCol.autoNectarWorkers = Mathf.Max(1, newCol.workers / 2);
                newCol.autoPollenWorkers = Mathf.Max(1, newCol.workers - newCol.autoNectarWorkers);
                newCol.autoWaxEnabled = true;
                newCol.autoRecruitLarvae = true;
                newCol.autoDevelopTimer = 3.5f;
                newCol.autoShareTimer = 9f;
                State.colonies.Add(newCol);
                SyncSharedMilitaryTechAcrossColonies();
                if (string.IsNullOrEmpty(State.telemetry.firstSubColonyChosen)) State.telemetry.firstSubColonyChosen = sq.targetNode.ToString();
                sq.settleReserveNectar = 0; sq.settleReservePollen = 0; sq.settleReserveWax = 0;
                OnAudioEvent?.Invoke("FoundColony");
                Notify($"Đã lập Tổ Con [{newCol.nameVi}]! Tổ Con (1 tầng) sẽ TỰ PHÁT TRIỂN, cống nạp tài nguyên & chi viện thủ nhà!");
                State.squads.Remove(sq);
            }
        }

        void TickAutonomousSubColony(ColonyData col, float dt)
        {
            // Keep auto-forage worker split smartly scaled as the sub-colony grows
            col.autoForageEnabled = true;
            col.autoWaxEnabled = col.nectar >= 14 && col.wax < 18;
            int targetN = Mathf.Max(1, Mathf.CeilToInt(col.workers * 0.6f));
            col.autoNectarWorkers = Mathf.Min(col.workers, targetN);
            col.autoPollenWorkers = Mathf.Max(0, col.workers - col.autoNectarWorkers);

            // 1. Autonomous Self-Development tick (every 5.5s): build rooms, recruit workers & combat bees, upgrade Queen!
            col.autoDevelopTimer -= dt;
            if (col.autoDevelopTimer <= 0f)
            {
                col.autoDevelopTimer = 5.5f;

                // Ensure steady local nectar/pollen trickle from nearby wild flora around the hollow so sub-colony never stalls!
                col.nectar = Mathf.Min(col.NectarCap, col.nectar + Mathf.Max(2, col.workers));
                col.pollen = Mathf.Min(col.PollenCap, col.pollen + Mathf.Max(1, (col.workers + 1) / 2));

                // 1a. Auto-recruit from pending larvae (grow Workers up to 4, then build a real standing combat garrison!)
                if (col.pendingLarvae > 0)
                {
                    BeeRole pickRole;
                    if (col.workers < 4) pickRole = BeeRole.Worker;
                    else if (IsRoleUnlocked(BeeRole.ArmorTank) && col.armorTanks < 2 && col.GetRoleHousingCap(BeeRole.ArmorTank) > col.armorTanks) pickRole = BeeRole.ArmorTank;
                    else if (IsRoleUnlocked(BeeRole.PollenMage) && col.pollenMages < 2 && col.GetRoleHousingCap(BeeRole.PollenMage) > col.pollenMages) pickRole = BeeRole.PollenMage;
                    else if (IsRoleUnlocked(BeeRole.WindAssassin) && col.windAssassins < 3 && col.GetRoleHousingCap(BeeRole.WindAssassin) > col.windAssassins) pickRole = BeeRole.WindAssassin;
                    else pickRole = (col.venomSpitters < col.guards) ? BeeRole.VenomSpitter : BeeRole.Guard;

                    HatchLarvaAs(col.colonyId, pickRole, true);
                }

                // 1b. Auto-build priority infrastructure if no room is currently under construction
                bool anyBuilding = col.EnumerateAllCells().Any(c => c.buildLeft > 0f);
                if (!anyBuilding)
                {
                    int emptyIdx = -1;
                    int open = col.GetCellCountForTier(1);
                    for (int i = 0; i < open; i++)
                        if (col.cells[i] != null && col.cells[i].room == RoomType.Empty) { emptyIdx = i; break; }

                    if (emptyIdx >= 0)
                    {
                        if (col.CountRooms(RoomType.HealingChamber) == 0 && col.wax >= 3 && col.pollen >= 2)
                            BuildRoom(col.colonyId, emptyIdx, RoomType.HealingChamber, 1);
                        else if (col.CountRooms(RoomType.HoneyPollenStorage) < 2 && col.wax >= 4)
                            BuildRoom(col.colonyId, emptyIdx, RoomType.HoneyPollenStorage, 1);
                        else if (col.CountRooms(RoomType.BroodChamber) < 2 && col.wax >= 3)
                            BuildRoom(col.colonyId, emptyIdx, RoomType.BroodChamber, 1);
                        else if (col.wax >= 2 && col.CountRooms(RoomType.BeeQuarters) < 6)
                        {
                            if (BuildRoom(col.colonyId, emptyIdx, RoomType.BeeQuarters, 1) == null)
                            {
                                // Assign newly built quarters to an unlocked combat role automatically!
                                BeeRole targetCaste = IsRoleUnlocked(BeeRole.ArmorTank) && col.GetRoleHousingCap(BeeRole.ArmorTank) == 0 ? BeeRole.ArmorTank
                                    : IsRoleUnlocked(BeeRole.WindAssassin) && col.GetRoleHousingCap(BeeRole.WindAssassin) == 0 ? BeeRole.WindAssassin
                                    : IsRoleUnlocked(BeeRole.PollenMage) && col.GetRoleHousingCap(BeeRole.PollenMage) == 0 ? BeeRole.PollenMage
                                    : (col.CountRooms(RoomType.BeeQuarters) % 2 == 0 ? BeeRole.VenomSpitter : BeeRole.Guard);
                                col.cells[emptyIdx].assignedCaste = targetCaste;
                            }
                        }
                    }
                    else if (col.queenLevel < 2 && col.nectar >= 26 && col.wax >= 8 && col.cells[0] != null && col.cells[0].queue.Count == 0)
                    {
                        EnqueueOrder(col.colonyId, 0, OrderType.QueenUpgrade, 1);
                    }
                }
            }

            // 2. Auto-Share Surplus Resources to Mother Hive (every 9s!)
            col.autoShareTimer -= dt;
            if (col.autoShareTimer <= 0f)
            {
                col.autoShareTimer = 9f;
                var mother = MotherColony;
                if (mother != null && mother.colonyId != col.colonyId && mother.hiveHp > 0)
                {
                    int sendN = col.nectar > 16 ? Mathf.Min(8, col.nectar - 12, Mathf.Max(0, mother.NectarCap - mother.nectar)) : 0;
                    int sendP = col.pollen > 10 ? Mathf.Min(5, col.pollen - 7, Mathf.Max(0, mother.PollenCap - mother.pollen)) : 0;
                    int sendW = col.wax > 8 ? Mathf.Min(3, col.wax - 5, Mathf.Max(0, mother.WaxCap - mother.wax)) : 0;
                    if (sendN + sendP + sendW > 0)
                    {
                        col.nectar -= sendN; mother.nectar += sendN;
                        col.pollen -= sendP; mother.pollen += sendP;
                        col.wax -= sendW; mother.wax += sendW;
                        col.totalSharedNectar += sendN;
                        col.totalSharedPollen += sendP;
                        col.totalSharedWax += sendW;
                        if (State.chapter == 4) State.c4SubColonyNectar += sendN;
                        OnStateChanged?.Invoke();
                    }
                }
            }
        }

        bool ArriveAtHomeColony(SquadData sq)
        {
            var col = GetColony(sq.homeColony) ?? MotherColony;
            if (sq.settleReserveNectar > 0 || sq.settleReservePollen > 0 || sq.settleReserveWax > 0)
            {
                col.nectar = Mathf.Min(col.NectarCap, col.nectar + sq.settleReserveNectar);
                col.pollen = Mathf.Min(col.PollenCap, col.pollen + sq.settleReservePollen);
                col.wax = Mathf.Min(col.WaxCap, col.wax + sq.settleReserveWax);
                sq.settleReserveNectar = 0; sq.settleReservePollen = 0; sq.settleReserveWax = 0;
            }
            if (sq.stolenCargoRecovered > 0) { col.nectar = Mathf.Min(col.NectarCap, col.nectar + sq.stolenCargoRecovered); sq.stolenCargoRecovered = 0; }
            if (sq.cargoAmount > 0)
            {
                int bonus = (sq.mutation == MutationId.SilkPollen && sq.cargoType == ResourceType.Pollen && sq.cargoAmount >= 6) ? 2 : 0;
                if (col.blockadeLeft > 0f) { sq.state = SquadState.WaitingOverflow; Notify("Kho đang bị phong tỏa!"); return false; }
                TryDepositCargo(col.colonyId, sq.deliveryTransactionId, sq.cargoType, sq.cargoAmount + bonus, out _, out int rem);
                if (sq.targetNode == NodeId.LonganGrove && State.chapter == 3) State.c3LonganTrips++;
                if (rem > 0)
                {
                    sq.cargoAmount = rem; sq.state = SquadState.WaitingOverflow;
                    OnAudioEvent?.Invoke("StorageFull");
                    Notify($"Kho đầy! Còn {rem} hàng chờ.");
                    return false;
                }
            }
            // CRITICAL: If this returning squad reaches home WHILE an Inside-Hive Defense battle is active,
            // immediately deploy its surviving combat bees straight into the fight (preserving exact HP)
            // instead of silently dropping them into idle barracks!
            var activeHiveBat = ActiveBattles.Find(b => !b.isFinished && b.kind == BattleKind.InsideHiveDefense && b.homeColony == col.colonyId);
            if (activeHiveBat != null && sq.TotalCombatCount > 0)
            {
                var arrivingSpecs = ExtractSquadCombatSpecs(sq, col);
                int injected = Combat.AddLiveReinforcementsWithExactHp(activeHiveBat, col, arrivingSpecs);
                if (injected > 0)
                    Notify($"Đội {sq.nameVi} vừa về tới {col.nameVi} và lập tức xông vào hộ giá (+{injected} quân)!");
            }
            else
            {
                // Peaceful return home: transfer any wounded away-battle survivors into HealingChamber now
                DepositSquadWoundedToHealing(col, sq);
            }

            FinalizeSquadHome(sq);
            return true;
        }

        void FinalizeSquadHome(SquadData sq)
        {
            var col = GetColony(sq.homeColony) ?? MotherColony;
            // Combat squads returning from SwarmCombat already record wounded bees in HealingChamber (col.woundedBees),
            // so avoid double-locking healthy survivors in recovering* timers.
            bool isCombatMission = sq.task == SquadTask.Reinforce || sq.task == SquadTask.Escort || sq.task == SquadTask.GuardHold;
            if (!isCombatMission)
            {
                if (sq.workersHp < sq.workers * BeeKingDefs.Roles[BeeRole.Worker].maxHp) col.recoveringWorkers.Add(BeeKingDefs.RestHealSeconds);
                if (sq.guardsHp < sq.guards * BeeKingDefs.Roles[BeeRole.Guard].maxHp) col.recoveringGuards.Add(BeeKingDefs.RestHealSeconds);
                if (sq.venomSpittersHp < sq.venomSpitters * BeeKingDefs.Roles[BeeRole.VenomSpitter].maxHp) col.recoveringSpitters.Add(BeeKingDefs.RestHealSeconds);
                if (sq.armorTanksHp < sq.armorTanks * BeeKingDefs.Roles[BeeRole.ArmorTank].maxHp) col.recoveringTanks.Add(BeeKingDefs.RestHealSeconds);
                if (sq.windAssassinsHp < sq.windAssassins * BeeKingDefs.Roles[BeeRole.WindAssassin].maxHp) col.recoveringAssassins.Add(BeeKingDefs.RestHealSeconds);
                if (sq.pollenMagesHp < sq.pollenMages * BeeKingDefs.Roles[BeeRole.PollenMage].maxHp) col.recoveringMages.Add(BeeKingDefs.RestHealSeconds);
            }
            State.telemetry.expeditionsCompleted++;
            if (sq.isAutoLoop && col.stopAfterCurrentTrip) { col.hasPinnedRoute = false; col.stopAfterCurrentTrip = false; }
        }

        void TickThreats(float dt)
        {
            for (int i = State.threats.Count - 1; i >= 0; i--)
            {
                var th = State.threats[i];
                if (!th.isActive) continue;
                if (th.spiderSnareCooldown > 0f) th.spiderSnareCooldown = Mathf.Max(0f, th.spiderSnareCooldown - dt);

                if (th.isProactiveRaid)
                {
                    if (PauseEnemyAttackTimers) continue;
                    th.pathProgress += dt / Mathf.Max(5f, th.marchTotalSeconds);
                    if (th.pathProgress >= 1f)
                    {
                        th.isProactiveRaid = false;
                        th.node = th.targetColony;
                        LaunchInsideHiveDefense(th.targetColony, th);
                    }
                    continue;
                }

                if (th.telegraphLeft > 0f)
                {
                    th.telegraphLeft = Mathf.Max(0f, th.telegraphLeft - dt);
                    if (th.telegraphLeft == 0f && th.type == ThreatType.AntRaider)
                    {
                        var col = GetColony(th.targetColony);
                        if (col != null && FreeTotalCombatBees(col) == 0 && !State.squads.Any(s => s.currentNode == th.node && s.TotalCombatCount > 0))
                        {
                            int steal = Mathf.Min(4, col.nectar);
                            col.nectar -= steal; th.stolenNectar = steal; State.c2DepotIntact = false;
                            OnAudioEvent?.Invoke("AntSteal");
                        }
                        LaunchInsideHiveDefense(th.targetColony, th);
                    }
                    continue;
                }

                if (th.type == ThreatType.HornetHunter || th.type == ThreatType.HornetBoss)
                {
                    if (th.bossTelegraphActive)
                    {
                        th.bossDiveLeft -= dt;
                        if (th.bossDiveLeft <= 0f)
                        {
                            th.bossTelegraphActive = false;
                            OnAudioEvent?.Invoke("BossDive");
                            foreach (var sq in State.squads.ToList())
                                if (sq.currentNode == th.node || sq.targetNode == th.bossTargetRouteNode) ApplyDamageToSquad(sq, 8, false);
                        }
                    }
                    if (th.durationLeft > 0f)
                    {
                        th.durationLeft -= dt;
                        if (th.durationLeft <= 0f) th.isActive = false;
                    }
                }
            }
        }

        void ResolveCombatSecond()
        {
            foreach (var th in State.threats)
            {
                if (!th.isActive || th.telegraphLeft > 0f || th.isProactiveRaid) continue;
                if (ActiveBattles.Any(b => !b.isFinished && b.threatId == th.threatId)) continue;

                var defenders = State.squads.Where(s => s.currentNode == th.node && s.TotalHp > 0 && s.state != SquadState.Retreating).ToList();
                var homeCol = BeeKingDefs.Nodes[th.node].type == NodeType.PlayerHive ? GetColony(th.node) : null;
                int homeFreeCombat = homeCol != null ? FreeTotalCombatBees(homeCol) : 0;
                if (defenders.Count == 0 && homeFreeCombat == 0) continue;

                int playerAtk = homeFreeCombat * 3;
                foreach (var sq in defenders)
                {
                    playerAtk += sq.guards * 3 + sq.venomSpitters * 4 + sq.armorTanks * 4 + sq.windAssassins * 6 + sq.pollenMages * 4;
                    sq.state = SquadState.InCombat;
                }

                int enemyAtk = th.attack;
                if (th.attackTimer > 0f) { th.attackTimer = Mathf.Max(0f, th.attackTimer - 1f); enemyAtk = 0; }
                if (playerAtk > 0)
                {
                    th.hp -= Mathf.Max(1, playerAtk);
                    OnAudioEvent?.Invoke("GuardStrike");
                    if (th.type == ThreatType.HornetBoss && th.maxHp > 0)
                    {
                        float pct = th.hp / (float)th.maxHp;
                        if (!th.boss60Triggered && pct <= 0.60f) TriggerBossDive(th, ref th.boss60Triggered);
                        else if (!th.boss30Triggered && pct <= 0.30f) TriggerBossDive(th, ref th.boss30Triggered);
                    }
                }
                if (enemyAtk > 0 && defenders.Count > 0) ApplyDamageToSquad(defenders[0], enemyAtk, true);
                if (th.hp <= 0)
                {
                    th.isActive = false;
                    OnAudioEvent?.Invoke("BattleWon");
                    if (th.stolenNectar > 0 && defenders.Count > 0) defenders[0].stolenCargoRecovered += th.stolenNectar;
                }
            }
        }

        void TriggerBossDive(ThreatData boss, ref bool flag)
        {
            flag = true; boss.bossTelegraphActive = true; boss.bossDiveLeft = 3f; boss.bossTargetRouteNode = NodeId.SharedDepot;
            OnAudioEvent?.Invoke("BossTelegraph");
            Notify("CẢNH BÁO BOSS: Vò vẽ đầu đàn sắp lao tuyến sau 3s!");
        }

        public void ApplyDamageToSquad(SquadData sq, int rawDamage, bool singleTargetPriority)
        {
            if (rawDamage <= 0) return;
            OnAudioEvent?.Invoke("Hit");
            if (sq.mutation == MutationId.PollenShield && !sq.pollenShieldUsedThisBattle && sq.TotalHp * 2 <= sq.MaxHp)
            {
                sq.pollenShieldUsedThisBattle = true; sq.pollenShieldLeft = 4f; sq.shieldLeft = Mathf.Max(sq.shieldLeft, 4f);
                OnAudioEvent?.Invoke("PollenShield");
            }
            float mult = (sq.holdBuffActive ? 0.8f : 1f) * (sq.mutation == MutationId.WaxArmor && sq.guardsHp > 0 ? 0.75f : 1f);
            int dmg = Mathf.Max(1, Mathf.RoundToInt(rawDamage * mult));

            if (dmg > 0 && sq.armorTanksHp > 0) { int t = Mathf.Min(sq.armorTanksHp, dmg); sq.armorTanksHp -= t; dmg -= t; }
            if (dmg > 0 && sq.guardsHp > 0) { int t = Mathf.Min(sq.guardsHp, dmg); sq.guardsHp -= t; dmg -= t; }
            if (dmg > 0 && sq.windAssassinsHp > 0) { int t = Mathf.Min(sq.windAssassinsHp, dmg); sq.windAssassinsHp -= t; dmg -= t; }
            if (dmg > 0 && sq.venomSpittersHp > 0) { int t = Mathf.Min(sq.venomSpittersHp, dmg); sq.venomSpittersHp -= t; dmg -= t; }
            if (dmg > 0 && sq.pollenMagesHp > 0) { int t = Mathf.Min(sq.pollenMagesHp, dmg); sq.pollenMagesHp -= t; dmg -= t; }
            if (dmg > 0 && sq.workersHp > 0) { int t = Mathf.Min(sq.workersHp, dmg); sq.workersHp -= t; dmg -= t; }
            if (dmg > 0 && sq.scoutsHp > 0) { int t = Mathf.Min(sq.scoutsHp, dmg); sq.scoutsHp -= t; dmg -= t; }
            if (dmg > 0 && sq.youngQueenHp > 0) sq.youngQueenHp = Mathf.Max(0, sq.youngQueenHp - dmg);

            var home = GetColony(sq.homeColony) ?? MotherColony;
            if (sq.youngQueens > 0 && sq.youngQueenHp * 2 < 26) { State.telemetry.squadsForcedRetreat++; StartReturnHome(sq); return; }

            if (sq.TotalHp <= 0)
            {
                int dropped = sq.cargoAmount / 2; sq.cargoAmount -= dropped;
                if (dropped > 0) { State.telemetry.cargoDroppedCount += dropped; OnAudioEvent?.Invoke("CargoLost"); }
                State.telemetry.squadsForcedRetreat++; MoveExhaustedBeesToRecovery(sq, home);
                State.squads.Remove(sq); OnAudioEvent?.Invoke("Exhausted");
            }
        }

        void MoveExhaustedBeesToRecovery(SquadData sq, ColonyData home)
        {
            for (int i = 0; i < sq.workers - Mathf.CeilToInt(sq.workersHp / 8f); i++) home.recoveringWorkers.Add(BeeKingDefs.ExhaustedRecoverySeconds);
            for (int i = 0; i < sq.scouts - Mathf.CeilToInt(sq.scoutsHp / 8f); i++) home.recoveringScouts.Add(BeeKingDefs.ExhaustedRecoverySeconds);
            for (int i = 0; i < sq.guards - Mathf.CeilToInt(sq.guardsHp / 23f); i++) home.recoveringGuards.Add(BeeKingDefs.ExhaustedRecoverySeconds);
            for (int i = 0; i < sq.venomSpitters - Mathf.CeilToInt(sq.venomSpittersHp / 14f); i++) home.recoveringSpitters.Add(BeeKingDefs.ExhaustedRecoverySeconds);
            for (int i = 0; i < sq.armorTanks - Mathf.CeilToInt(sq.armorTanksHp / 46f); i++) home.recoveringTanks.Add(BeeKingDefs.ExhaustedRecoverySeconds);
            for (int i = 0; i < sq.windAssassins - Mathf.CeilToInt(sq.windAssassinsHp / 19f); i++) home.recoveringAssassins.Add(BeeKingDefs.ExhaustedRecoverySeconds);
            for (int i = 0; i < sq.pollenMages - Mathf.CeilToInt(sq.pollenMagesHp / 18f); i++) home.recoveringMages.Add(BeeKingDefs.ExhaustedRecoverySeconds);
        }

        public void SpawnThreat(ThreatType type, NodeId node, NodeId targetColony = NodeId.MotherHive, int cellIdx = -1)
        {
            var th = new ThreatData { threatId = NewId("th"), type = type, node = node, targetColony = targetColony, targetCellIndex = cellIdx, isActive = true };
            var cat = BeeKingDefs.Enemies.TryGetValue(type, out var c) ? c : BeeKingDefs.Enemies[ThreatType.AntRaider];
            th.hp = th.maxHp = cat.baseHp;
            th.attack = cat.baseAttack;
            switch (type)
            {
                case ThreatType.AntRaider: th.telegraphLeft = 6f; OnAudioEvent?.Invoke("AntTrail"); break;
                case ThreatType.HiveLarvaRaider: OnAudioEvent?.Invoke("AntTrail"); LaunchInsideHiveDefense(targetColony, th); break;
                case ThreatType.SpiderAmbusher: OnAudioEvent?.Invoke("SilkWarning"); break;
                case ThreatType.HornetHunter: th.telegraphLeft = 3f; th.durationLeft = 24f; OnAudioEvent?.Invoke("HornetWarning"); break;
                case ThreatType.RivalColony: OnAudioEvent?.Invoke("RivalSighted"); break;
                case ThreatType.WaxBorer:
                    var col = GetColony(targetColony);
                    if (col != null && cellIdx >= 0 && cellIdx < 19) { col.cells[cellIdx].hasWaxBorer = true; col.cells[cellIdx].borerCrackLeft = 12f; }
                    OnAudioEvent?.Invoke("BorerEggCrack");
                    break;
                case ThreatType.HornetBoss: th.telegraphLeft = 3f; th.durationLeft = 55f; OnAudioEvent?.Invoke("BossArrival"); break;
            }
            State.threats.Add(th);
            OnStateChanged?.Invoke();
        }

        public string SaveCheckpointSnapshot(string checkpointId)
        {
            State.checkpointId = checkpointId; State.checkpointSnapshotJson = "";
            string snap = JsonUtility.ToJson(State, false);
            State.checkpointSnapshotJson = snap;
            AtomicSaveManager.WriteSave(State);
            OnAudioEvent?.Invoke("Checkpoint");
            return snap;
        }

        public void RestoreCheckpointPreservingMarks()
        {
            if (string.IsNullOrEmpty(State.checkpointSnapshotJson)) return;
            int marks = State.adaptationMarks;
            var unlocked = new List<MutationId>(State.unlockedMutations);
            var rewards = new List<string>(State.claimedRewardIds);
            var quests = new List<string>(State.claimedQuestIds);
            var txs = new List<string>(State.claimedTransactionIds);

            var restored = JsonUtility.FromJson<KingdomSaveData>(State.checkpointSnapshotJson);
            if (restored == null) return;
            restored.adaptationMarks = marks; restored.unlockedMutations = unlocked;
            restored.claimedRewardIds = rewards; restored.claimedQuestIds = quests;
            foreach (var tx in txs) if (!restored.claimedTransactionIds.Contains(tx)) restored.claimedTransactionIds.Add(tx);
            restored.checkpointSnapshotJson = State.checkpointSnapshotJson;
            State = restored;
            OnAudioEvent?.Invoke("Retry"); OnStateChanged?.Invoke();
        }

        public bool GrantUniqueReward(string rewardId, int marks)
        {
            if (State.claimedRewardIds.Contains(rewardId)) return false;
            State.claimedRewardIds.Add(rewardId); State.adaptationMarks += marks;
            OnAudioEvent?.Invoke("UI_Reward");
            return true;
        }

        public void Notify(string msg) { OnNotice?.Invoke(msg); OnStateChanged?.Invoke(); }
    }
}
