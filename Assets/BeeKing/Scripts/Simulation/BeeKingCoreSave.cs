using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BeeKing.Data
{
    [Serializable]
    public class BroodBatchData
    {
        public string batchId;
        public OrderType order;
        public float timeLeft;
        public float totalDuration;
    }

    [Serializable]
    public class WoundedBeeData
    {
        public BeeRole role;
        public float hp;
        public float maxHp;
    }

    [Serializable]
    public class CombCellData
    {
        public int index;
        public RoomType room = RoomType.Empty;
        public BeeRole assignedCaste = BeeRole.Worker;
        public int roomLevel = 1;
        public float buildLeft;
        public float buildDuration;
        public bool mamAssigned;
        public bool hasWaxBorer;
        public float borerCrackLeft;
        public float borerStallLeft;
        public List<BroodBatchData> queue = new List<BroodBatchData>();

        public bool IsReady => room != RoomType.Empty && buildLeft <= 0f;
        public bool IsBusy => buildLeft > 0f || queue.Count > 0 || hasWaxBorer;
    }

    [Serializable]
    public class ColonyData
    {
        public NodeId colonyId;
        public string nameVi;
        public bool isMotherHive;
        public bool isOwned;
        public int queenLevel = 1;
        public int hiveHp = 60;
        public int nectar;
        public int pollen;
        public int wax;

        // Population counts (regular + evolved combat castes)
        public int workers;
        public int scouts;
        public int guards;
        public int venomSpitters;
        public int armorTanks;
        public int windAssassins;
        public int pollenMages;
        public int youngQueens;

        // Larva recruitment pool hatched by Queen / Brood Chambers
        public int pendingLarvae = 1;
        public float queenLayTimer = 26f;
        public bool autoRecruitLarvae;
        public BeeRole autoRecruitRole = BeeRole.Worker;

        // Auto-Foraging Worker Allocation & Healing Sanctuary
        public bool autoForageEnabled;
        public int autoNectarWorkers = 2;
        public int autoPollenWorkers = 1;
        public float autoForageTimer = 1.5f;
        public bool forageDepletedWaitingExplore;
        public string forageDepletedMsg = "";
        public bool autoWaxEnabled;
        public List<WoundedBeeData> woundedBees = new List<WoundedBeeData>();

        // 2-Tier Hive Expansion (Tầng 1 & Tầng 2 progressively expand 7 -> 12 -> 19 hex cells!)
        public int unlockedTiers = 1;
        public int tier2Level = 1;
        public int tier3Level = 1; // legacy field kept for save compatibility
        public CombCellData[] cells = new CombCellData[19];
        public CombCellData[] tier2Cells = new CombCellData[19];
        public CombCellData[] tier3Cells = new CombCellData[19]; // legacy field kept for save compatibility

        // Army Growth Boosts & Military Institute Quality Tech Levels (0..5)
        public float royalJellyLeft;
        public int squadCapTechLevel;
        public int attackTechLevel;
        public int armorTechLevel;
        public int hasteTechLevel;
        public int combatSupportTechLevel;

        // Recovery & rest timers
        public List<float> recoveringWorkers = new List<float>();
        public List<float> recoveringScouts = new List<float>();
        public List<float> recoveringGuards = new List<float>();
        public List<float> recoveringSpitters = new List<float>();
        public List<float> recoveringTanks = new List<float>();
        public List<float> recoveringAssassins = new List<float>();
        public List<float> recoveringMages = new List<float>();
        public List<float> recoveringYoungQueens = new List<float>();

        public RoomType queuedBuildRoom = RoomType.Empty;
        public int queuedBuildCell = -1;
        public int queuedBuildTier = 1;

        // Dance floor auto-repeat state
        public bool hasPinnedRoute;
        public NodeId pinnedTarget = NodeId.Wildflower;
        public ResourceType pinnedResource = ResourceType.Nectar;
        public int pinnedWorkers = 4;
        public int pinnedGuards = 0;
        public bool stopAfterCurrentTrip;

        // Defense & status
        public float blockadeLeft;
        public float antAttackCooldown;
        public int mutSwapCellPending;
        public string mutSwapSquadId;
        public MutationId mutSwapTarget;
        public float mutSwapLeft;

        public int bonusHiveMaxHp;
        // Autonomous Sub-Colony self-development & shared resource tribute
        public bool autoDevelopEnabled = true;
        public float autoDevelopTimer = 4f;
        public float autoShareTimer = 9f;
        public int totalSharedNectar;
        public int totalSharedPollen;
        public int totalSharedWax;
        public int OpenCellCount => BeeKingDefs.OpenCellsForQueenLevel(queenLevel);
        public int MaxUnlockedTier => 1;
        public int GetTierLevel(int tier) => tier <= 1 ? Mathf.Clamp(queenLevel, 1, 3) : Mathf.Clamp(tier2Level, 1, 3);
        public int HiveMaxHp => 60 + (queenLevel - 1) * 24 + (MaxUnlockedTier >= 2 ? 24 + (Mathf.Clamp(tier2Level, 1, 3) - 1) * 10 : 0) + bonusHiveMaxHp;
        public int MaxSquadSize => BeeKingDefs.MaxRegularBeesPerSquad + squadCapTechLevel * 4;
        public int HealingBedCount => 6 * CountReadyRooms(RoomType.HealingChamber) + 2 * SumReadyLevelBonus(RoomType.HealingChamber);
        public int MaxMilitaryTechLevel => (SumReadyLevelBonus(RoomType.GuardStation) > 0 || CountReadyRooms(RoomType.GuardStation) >= 2) ? 5 : 3;
        public float MilitaryAuraBonus => SumReadyLevelBonus(RoomType.GuardStation) > 0 ? 0.06f : 0f;
        public float CombatAttackMultiplier => (1f + attackTechLevel * 0.12f) * (1f + MilitaryAuraBonus);
        public int CombatFlatAttackBonus => attackTechLevel >= 4 ? 1 : 0;
        public float CombatHpMultiplier => (1f + armorTechLevel * 0.14f) * (1f + MilitaryAuraBonus);
        public float CombatArmorDamageMultiplier => Mathf.Clamp(1f - armorTechLevel * 0.03f, 0.80f, 1f);
        public float CombatAttackIntervalMultiplier => 1f / (1f + hasteTechLevel * 0.07f);
        public float CombatCritChanceBonus => hasteTechLevel * 0.03f;
        // Base PollenMage bomb heals +2 HP; upgrading Viện Quân Sự Support branch boosts it: C1 -> +3 HP, C3 -> +4 HP, C5 -> +5 HP!
        public int CombatPollenHealBonus => combatSupportTechLevel <= 0 ? 0 : (combatSupportTechLevel >= 5 ? 3 : (combatSupportTechLevel >= 3 ? 2 : 1));
        public int CombatBleedDmgBonus => combatSupportTechLevel >= 5 ? 2 : (combatSupportTechLevel >= 3 ? 1 : 0);
        public int CombatKillSustainHeal => combatSupportTechLevel <= 0 ? 0 : (combatSupportTechLevel >= 4 ? 2 : 1);
        public float CombatShieldCooldownReduction => combatSupportTechLevel * 1.0f;

        public int SumReadyLevelBonus(RoomType room)
        {
            int b = 0;
            foreach (var c in EnumerateAllCells()) if (c.room == room && c.IsReady && c.roomLevel > 1) b++;
            return b;
        }

        public bool TryFindRoomLocation(RoomType room, out int foundTier, out int foundCell)
        {
            for (int t = 1; t <= MaxUnlockedTier; t++)
            {
                var arr = GetCellsForTier(t);
                int max = GetCellCountForTier(t);
                if (arr == null) continue;
                for (int i = 0; i < max; i++)
                {
                    if (arr[i] != null && arr[i].room == room && arr[i].IsReady)
                    {
                        foundTier = t; foundCell = i; return true;
                    }
                }
            }
            foundTier = 1; foundCell = 0;
            return false;
        }

        public int GetQueenTier() => TryFindRoomLocation(RoomType.QueenChamber, out int t, out _) ? t : 1;
        public int GetBroodDeepestTier()
        {
            int best = 1;
            for (int t = 1; t <= MaxUnlockedTier; t++)
            {
                var arr = GetCellsForTier(t);
                int max = GetCellCountForTier(t);
                if (arr == null) continue;
                for (int i = 0; i < max; i++)
                    if (arr[i] != null && arr[i].room == RoomType.BroodChamber && arr[i].IsReady)
                        best = Mathf.Max(best, t);
            }
            return best;
        }

        // Deeper placement of Queen / Brood in Tier 2 grants tangible defensive fortification bonuses against raids (-30% damage)
        public float GetDefenseDepthDamageMultiplier()
        {
            int d = Mathf.Max(GetQueenTier(), GetBroodDeepestTier());
            return d >= 2 ? 0.70f : 1.0f;
        }

        public int GetRoleHousingCap(BeeRole role)
        {
            if (role == BeeRole.YoungQueen) return CountReadyRooms(RoomType.YoungQueenChamber);
            int sum = 0;
            foreach (var c in EnumerateAllCells())
                if (c.room == RoomType.BeeQuarters && c.IsReady && c.assignedCaste == role)
                    sum += BeeKingDefs.GetQuartersCapacity(role, c.roomLevel);
            // Evolved combat species (ArmorTank, WindAssassin, PollenMage) REQUIRE building & assigning dedicated BeeQuarters first!
            if (sum == 0 && (role == BeeRole.ArmorTank || role == BeeRole.WindAssassin || role == BeeRole.PollenMage))
                return 0;
            if (sum == 0 && unlockedTiers >= 1)
                return role == BeeRole.Scout ? 4 : 6;
            return sum;
        }

        public int GetRoleTotalCount(BeeRole role) => role switch
        {
            BeeRole.Worker => workers,
            BeeRole.Scout => scouts,
            BeeRole.Guard => guards,
            BeeRole.VenomSpitter => venomSpitters,
            BeeRole.ArmorTank => armorTanks,
            BeeRole.WindAssassin => windAssassins,
            BeeRole.PollenMage => pollenMages,
            BeeRole.YoungQueen => youngQueens,
            _ => 0
        };

        public int TotalCombatBees => guards + venomSpitters + armorTanks + windAssassins + pollenMages;

        public int CountWounded(BeeRole role)
        {
            int n = 0;
            if (woundedBees != null) foreach (var w in woundedBees) if (w.role == role) n++;
            return n;
        }

        public int TotalWounded => woundedBees != null ? woundedBees.Count : 0;

        public int PopCap
        {
            get
            {
                int quartersSum = 0;
                foreach (var c in EnumerateAllCells())
                    if (c.room == RoomType.BeeQuarters && c.IsReady)
                        quartersSum += BeeKingDefs.GetQuartersCapacity(c.assignedCaste, c.roomLevel);
                int byLevel = BeeKingDefs.PopCapForQueenLevel(queenLevel) + (MaxUnlockedTier >= 2 ? 36 : 0);
                return Mathf.Max(byLevel, 1 + quartersSum + (MaxUnlockedTier >= 2 ? 30 : 0));
            }
        }
        public int NectarCap => 80 + 40 * CountReadyRooms(RoomType.HoneyPollenStorage) + (MaxUnlockedTier - 1) * 35;
        public int PollenCap => 45 + 20 * CountReadyRooms(RoomType.HoneyPollenStorage) + (MaxUnlockedTier - 1) * 22;
        public int WaxCap => 36 + 12 * CountReadyRooms(RoomType.HoneyPollenStorage) + (MaxUnlockedTier - 1) * 14;

        public CombCellData[] GetCellsForTier(int tier)
        {
            if (tier <= 1) return cells;
            return tier2Cells;
        }

        public int GetCellCountForTier(int tier)
        {
            if (tier <= 1) return OpenCellCount;
            if (tier == 2) return MaxUnlockedTier >= 2 ? BeeKingDefs.OpenCellsForSubTierLevel(Mathf.Clamp(tier2Level, 1, 3)) : 0;
            return 0;
        }

        public IEnumerable<CombCellData> EnumerateAllCells()
        {
            if (cells != null) foreach (var c in cells) if (c != null) yield return c;
            if (MaxUnlockedTier >= 2 && tier2Cells != null) foreach (var c in tier2Cells) if (c != null) yield return c;
        }

        public int CountRooms(RoomType r)
        {
            int n = queuedBuildRoom == r ? 1 : 0;
            foreach (var c in EnumerateAllCells()) if (c.room == r) n++;
            return n;
        }

        public int CountReadyRooms(RoomType r)
        {
            int n = 0;
            foreach (var c in EnumerateAllCells()) if (c.room == r && c.IsReady) n++;
            return n;
        }

        public int CountBuildingWorkers()
        {
            int n = 0;
            for (int t = 1; t <= unlockedTiers; t++)
            {
                var arr = GetCellsForTier(t);
                int max = GetCellCountForTier(t);
                if (arr == null) continue;
                for (int i = 0; i < max; i++)
                {
                    if (arr[i] != null && arr[i].buildLeft > 0f && !(queuedBuildRoom != RoomType.Empty && queuedBuildCell == i && queuedBuildTier == t))
                        n++;
                }
            }
            return n;
        }

        public int ReservedPopulation()
        {
            int n = 0;
            foreach (var c in EnumerateAllCells())
            {
                foreach (var b in c.queue)
                {
                    n += (b.order == OrderType.Worker || b.order == OrderType.Guard || b.order == OrderType.VenomSpitter || b.order == OrderType.WindAssassin) ? 2 :
                         (b.order == OrderType.Scout || b.order == OrderType.YoungQueen || b.order == OrderType.ArmorTank || b.order == OrderType.PollenMage ? 1 : 0);
                }
            }
            return n;
        }

        public int TotalPopulation => 1 + workers + scouts + guards + venomSpitters + armorTanks + windAssassins + pollenMages + youngQueens;
    }

    [Serializable]
    public class NodeRuntimeData
    {
        public NodeId id;
        public bool discovered;
        public bool isOwned;
        public bool contested;
        public bool heldByRival;
        public float rivalHoldLeft;
        public int currentNectar;
        public int currentPollen;
        public float cycleClock;
        public float wildflowerRegenTimer;
        public bool isBlooming;
        public bool silkActive;
        public float silkClearedTimer;
        public bool scoutSurveyRevealedAdjacent;

        // Stronghold & Mini-Boss state on world map
        public bool strongholdActive;
        public int strongholdHp;
        public int strongholdMaxHp;
        public int strongholdTierIndex;     // Progressive difficulty within chapter: 0 = Ổ #1 (cơ bản), 1 = Ổ #2 (khó hơn), 2 = Ổ #3 (tinh nhuệ)...
        public int strongholdGrownGarrison; // Extra defenders bred over time while left unconquered!
        public float strongholdGrowthTimer;
        public float nextRaidTimer;
        public bool miniBossPresent;
        public bool isRoamingMiniBoss;
        public ThreatType miniBossType;
    }

    [Serializable]
    public class SquadData
    {
        public string squadId;
        public string nameVi;
        public NodeId homeColony;
        public NodeId currentNode;
        public NodeId targetNode;
        public List<NodeId> routePath = new List<NodeId>();
        public int routeIndex;
        public float segmentProgress;
        public float segmentDistance;

        public SquadState state = SquadState.IdleAtHive;
        public SquadTask task = SquadTask.Forage;
        public ResourceType cargoType = ResourceType.Nectar;

        public int workers;
        public int scouts;
        public int guards;
        public int venomSpitters;
        public int armorTanks;
        public int windAssassins;
        public int pollenMages;
        public int youngQueens;
        public SpecialistId specialist = SpecialistId.None;
        public MutationId mutation = MutationId.None;

        public int workersHp;
        public int scoutsHp;
        public int guardsHp;
        public int venomSpittersHp;
        public int armorTanksHp;
        public int windAssassinsHp;
        public int pollenMagesHp;
        public int youngQueenHp;
        public List<WoundedBeeData> unitHps = new List<WoundedBeeData>();

        public int cargoAmount;
        public string deliveryTransactionId;
        public bool useDetour;
        public bool useWestBypass;
        public bool isAutoLoop;
        public bool isLentDefenseAid;

        public float taskTimer;
        public float taskDuration;
        public float shieldLeft;
        public float shieldCooldown;
        public float disengageLeft;
        public float stationarySeconds;
        public bool holdBuffActive;
        public float snareLeft;
        public float pollenShieldLeft;
        public bool pollenShieldUsedThisBattle;
        public bool durableWindUsedThisTrip;
        public int settleReserveNectar;
        public int settleReservePollen;
        public int settleReserveWax;
        public int stolenCargoRecovered;

        public int TotalCombatCount => guards + venomSpitters + armorTanks + windAssassins + pollenMages;
        public int TotalRegularCount => workers + scouts + TotalCombatCount;
        public int TotalHp => workersHp + scoutsHp + guardsHp + venomSpittersHp + armorTanksHp + windAssassinsHp + pollenMagesHp + youngQueenHp;
        public int MaxHp => workers * 8 + scouts * 8 + guards * 23 + venomSpitters * 14 + armorTanks * 46 + windAssassins * 13 + pollenMages * 17 + youngQueens * 26;
    }

    [Serializable]
    public class ThreatData
    {
        public string threatId;
        public ThreatType type;
        public NodeId node;
        public NodeId targetColony;
        public int targetCellIndex = -1;
        public int hp;
        public int maxHp;
        public int attack;
        public float attackTimer;
        public float telegraphLeft;
        public float durationLeft;
        public int stolenNectar;
        public bool isActive;
        public bool boss60Triggered;
        public bool boss30Triggered;
        public bool bossTelegraphActive;
        public float bossDiveLeft;
        public NodeId bossTargetRouteNode = NodeId.SharedDepot;
        public string engagedSquadId;
        public float spiderSnareCooldown;
        public float pathProgress;
        public bool isProactiveRaid;
        public NodeId originStronghold = NodeId.AntOutpost;
        public float marchTotalSeconds = 20f;
    }

    [Serializable]
    public class FormationPreset
    {
        public string nameVi;
        public int workers;
        public int scouts;
        public int guards;
        public int venomSpitters;
        public bool includeYoungQueen;
    }

    [Serializable]
    public class PlaytestTelemetry
    {
        public float[] chapterClearTimes = new float[7];
        public string firstSubColonyChosen = "";
        public int cargoDroppedCount;
        public int squadsForcedRetreat;
        public int foragingMutationUses;
        public int flightMutationUses;
        public int defenseMutationUses;
        public int expeditionsCompleted;
        public int battlesWon;
        public int strongholdsConquered;
        public int miniBossesDefeated;
        public int larvaeRecruited;
        public int scoutsCompleted;
        public int quartersReassigned;
        public int royalJellyUsed;
        public int subColonyManaged;
    }

    [Serializable]
    public class GameSettingsData
    {
        public float musicVolume = 0.6f;
        public float sfxVolume = 0.85f;
        public bool muted;
        public bool vibrationEnabled = true;
        public bool reducedMotion;
        public bool highContrastTrails;
        public bool cameraShake = true;
        public bool hasSeenIntroCutscene;
        public int highestUnlockedChapter = 1;
        public int graphicsTier = 1; // 0 = Thấp (Mượt), 1 = Trung, 2 = Cao
        public int targetFps = 60;   // 30 = Tiết kiệm pin, 60 = Mượt
        public int bestEndlessWave;
        public int bestEndlessScore;
        public string bestEndlessRank = "";
        public string bestDailyDateKey = "";
        public int bestDailyWave;
        public int bestDailyScore;
    }

    [Serializable]
    public class KingdomSaveData
    {
        public int saveVersion = 4;
        public GameMode mode = GameMode.Campaign;
        public int chapter = 1;
        public int chapterStage = 0;
        public int mapLayoutSeed = 0;
        public string checkpointId = "C1_START";
        public float playTimeSeconds;
        public int adaptationMarks;
        public List<MutationId> unlockedMutations = new List<MutationId>();
        public List<BlessingId> activeBlessings = new List<BlessingId>();
        public bool chapterFirstMiniBossBlessingDropped;
        public List<NodeId> purifiedNodes = new List<NodeId>();
        public List<string> claimedRewardIds = new List<string>();
        public List<string> claimedTransactionIds = new List<string>();
        public List<SpecialistId> unlockedSpecialists = new List<SpecialistId>();

        // Tutorial, Quests & Fog-of-War
        public int tutorialStep = 0;
        public bool tutorialCompleted;
        public int activeQuestIndex = 0;
        public List<string> claimedQuestIds = new List<string>();
        public List<string> skippedQuestIds = new List<string>();
        public List<string> seenDialogueIds = new List<string>();
        public int totalNectarDelivered;
        public int totalRoomsBuilt;
        public int repeatableQuestCount;
        public float scoutVisionRadius = BeeKingDefs.BaseVisionRadius;
        public float miniBossSpawnTimer = 38f;
        public float globalRaidCooldown;

        public List<ColonyData> colonies = new List<ColonyData>();
        public List<NodeRuntimeData> nodes = new List<NodeRuntimeData>();
        public List<SquadData> squads = new List<SquadData>();
        public List<ThreatData> threats = new List<ThreatData>();
        public List<FormationPreset> savedFormations = new List<FormationPreset>();
        public PlaytestTelemetry telemetry = new PlaytestTelemetry();

        // Campaign counters
        public int c1NectarDelivered;
        public bool c1AllReturnedTogether = true;
        public int c2PollenDelivered;
        public bool c2DepotIntact = true;
        public int c3LonganTrips;
        public int c4SubColonyNectar;
        public int c5AllyPollenParcels;
        public float c5TimerLeft = 360f;
        public bool c5HadTwoSubColonies;
        public float windClock;
        public float windActiveLeft;
        public int c6SharedNectar;
        public float c6TimerLeft = 180f;
        public bool c6RallyPlaced;
        public float c6AllyArriveLeft;
        public bool c6AllyArrived;
        public bool c6Completed;
        public bool c6EndlessMode;
        public int endlessFestivalCount;
        public float sandboxWaveTimer = 45f;
        // Endless Survival ("Sinh Tồn Vô Tận") Wave Defense state
        public int endlessWave;
        public int endlessBossesDefeated;
        public int endlessEnemiesDefeated;
        public float endlessWaveCountdown = 16f;
        public bool endlessWaveActive;
        public bool endlessGameOver;
        public bool endlessTurn1BlessingOffered;
        public WaveHazardType activeWaveHazard = WaveHazardType.None;
        public WaveHazardType nextWaveHazard = WaveHazardType.None;
        public bool isDailyRun;
        public string dailyDateKey = "";
        public int dailySeed;
        public int dailyDraftCursor;

        public bool chapterClearSummaryPending;
        public bool chapterBossSpawned;
        public int lastClearedChapter;
        public int highestUnlockedChapter = 1;

        public string checkpointSnapshotJson;
    }

    public static class AtomicSaveManager
    {
        public static string SavePath => Path.Combine(Application.persistentDataPath, "beeking_save.json");
        public static string BackupPath => Path.Combine(Application.persistentDataPath, "beeking_save.json.bak");
        public static string TempPath => Path.Combine(Application.persistentDataPath, "beeking_save.json.tmp");
        public static string SettingsPath => Path.Combine(Application.persistentDataPath, "beeking_settings.json");

        public static bool WriteSave(KingdomSaveData data, string overridePath = null)
        {
            string target = overridePath ?? SavePath;
            string tmp = target + ".tmp";
            string bak = target + ".bak";
            try
            {
                string dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string json = JsonUtility.ToJson(data, false);
                File.WriteAllText(tmp, json);
                var verify = JsonUtility.FromJson<KingdomSaveData>(File.ReadAllText(tmp));
                if (verify == null || verify.colonies == null || verify.colonies.Count == 0)
                    throw new InvalidDataException("Save verification failed.");
                if (File.Exists(target))
                {
                    File.Copy(target, bak, true);
                    File.Delete(target);
                }
                File.Move(tmp, target);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("BeeKing AtomicSave write failed: " + ex.Message);
                return false;
            }
        }

        public static bool HasValidSave(out KingdomSaveData preview)
        {
            preview = LoadSave();
            return preview != null && preview.colonies != null && preview.colonies.Count > 0;
        }

        public static void DeleteSave(string overridePath = null)
        {
            string target = overridePath ?? SavePath;
            try { if (File.Exists(target)) File.Delete(target); } catch { }
            try { if (File.Exists(target + ".bak")) File.Delete(target + ".bak"); } catch { }
            try { if (File.Exists(target + ".tmp")) File.Delete(target + ".tmp"); } catch { }
        }

        public static KingdomSaveData LoadSave(string overridePath = null)
        {
            string target = overridePath ?? SavePath;
            string bak = target + ".bak";
            if (TryParse(target, out var main)) return main;
            if (TryParse(bak, out var backup))
            {
                Debug.LogWarning("BeeKing Save corrupted; restored from backup.");
                return backup;
            }
            return null;
        }

        static CombCellData[] NormalizeTierArray(CombCellData[] src)
        {
            var dst = new CombCellData[19];
            for (int i = 0; i < 19; i++)
            {
                if (src != null && i < src.Length && src[i] != null)
                {
                    dst[i] = src[i];
                    dst[i].index = i;
                    if (dst[i].roomLevel < 1) dst[i].roomLevel = 1;
                }
                else
                {
                    dst[i] = new CombCellData { index = i };
                }
            }
            return dst;
        }

        static bool TryParse(string path, out KingdomSaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return false;
                var parsed = JsonUtility.FromJson<KingdomSaveData>(json);
                if (parsed == null || parsed.colonies == null || parsed.colonies.Count == 0) return false;
                foreach (var c in parsed.colonies)
                {
                    c.cells = NormalizeTierArray(c.cells);
                    c.tier2Cells = NormalizeTierArray(c.tier2Cells);
                    c.tier3Cells = NormalizeTierArray(c.tier3Cells);
                    if (c.unlockedTiers < 1) c.unlockedTiers = 1;
                    if (c.tier2Level < 1) c.tier2Level = 1;
                    if (c.tier3Level < 1) c.tier3Level = 1;
                    if (c.hiveHp <= 0 || c.hiveHp > c.HiveMaxHp) c.hiveHp = c.HiveMaxHp;
                    if (c.woundedBees == null) c.woundedBees = new List<WoundedBeeData>();
                    if (c.recoveringTanks == null) c.recoveringTanks = new List<float>();
                    if (c.recoveringAssassins == null) c.recoveringAssassins = new List<float>();
                    if (c.recoveringMages == null) c.recoveringMages = new List<float>();
                }
                // Auto-rescue any legacy stuck combat squads from earlier saves so they return home cleanly
                if (parsed.squads != null)
                {
                    for (int i = parsed.squads.Count - 1; i >= 0; i--)
                    {
                        var sq = parsed.squads[i];
                        if (sq == null) { parsed.squads.RemoveAt(i); continue; }
                        if (sq.state == SquadState.InCombat && (sq.task == SquadTask.Reinforce || sq.task == SquadTask.Escort))
                        {
                            sq.state = SquadState.ReturningHome;
                            sq.routePath = new List<NodeId> { sq.currentNode, sq.homeColony };
                            sq.routeIndex = 0; sq.segmentProgress = 0f; sq.segmentDistance = 8f;
                        }
                    }
                }
                if (parsed.skippedQuestIds == null) parsed.skippedQuestIds = new List<string>();
                if (parsed.seenDialogueIds == null) parsed.seenDialogueIds = new List<string>();
                if (parsed.activeBlessings == null) parsed.activeBlessings = new List<BlessingId>();
                if (parsed.purifiedNodes == null) parsed.purifiedNodes = new List<NodeId>();
                if (parsed.scoutVisionRadius < 8f) parsed.scoutVisionRadius = BeeKingDefs.BaseVisionRadius;
                if (parsed.mapLayoutSeed == 0) parsed.mapLayoutSeed = 104729 + parsed.chapter * 7919;
                data = parsed;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void SaveSettings(GameSettingsData settings)
        {
            try
            {
                File.WriteAllText(SettingsPath, JsonUtility.ToJson(settings, true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Failed to save settings: " + ex.Message);
            }
        }

        public static GameSettingsData LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    var s = JsonUtility.FromJson<GameSettingsData>(File.ReadAllText(SettingsPath));
                    if (s != null) return s;
                }
            }
            catch { }
            return new GameSettingsData();
        }
    }
}
